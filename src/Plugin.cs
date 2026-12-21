using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Runtime;
using A=Autodesk.AutoCAD.ApplicationServices.Application;
using F=System.Windows.Forms;
using Ex=System.Exception;
[assembly:AssemblyVersion("1.0.2.0")]
[assembly:CommandClass(typeof(StampU.Plugin))][assembly:ExtensionApplication(typeof(StampU.Plugin))]
namespace StampU {
public class Plugin : IExtensionApplication {
 public void Initialize(){var doc=A.DocumentManager.MdiActiveDocument;if(doc!=null)doc.Editor.WriteMessage("\nStampU 1.0.2 загружен. Проверка выбранных форматов и редактор: ШТАМП или STAMPU. Только проверка всей модели: STAMPUCHECK.\n");}
 public void Terminate(){}
 static object Get(object obj,string key,params object[] args){
 return obj.GetType().InvokeMember(key,BindingFlags.GetProperty,null,obj,args);}
 static object Try(object obj,string key,params object[] args){try{return Get(obj,key,args);}catch(Ex){return null;}}
 static string Str(object x){return Convert.ToString(x).Trim();}
 static string Read(object p){object v=((Multicad.McProperty)p).GetValue();if(v!=null&&!(v is string)&&!v.GetType().IsPrimitive&&!(v is decimal))throw new InvalidOperationException("Составное свойство");return Convert.ToString(v);}
 class Sheet{
 public ObjectId Id; public Frame Box; public string Handle,Code="",Title="",Note="",Issue="";
 public Dictionary<string,string> Labels=new Dictionary<string,string>(); public Dictionary<string,object> Props=new Dictionary<string,object>();
 public Dictionary<string,string> Old=new Dictionary<string,string>();
 public string Val(string k){return Old.ContainsKey(k)?Old[k]:"";}
 public void Probe(Entity e,StringBuilder log){
 try{
 var ptr=e.ObjectId.OldIdPtr;
 var mid=Multicad.McObjectId.FromOldIdPtr(ptr);
 if(mid.ToOldIdPtr()!=ptr)throw new InvalidOperationException("ID не совпадает");
 var obj=mid.GetObject();
 if(obj==null)throw new InvalidOperationException("Нет объекта MultiCAD");
 log.AppendLine("Object "+obj.GetType().FullName);
 var source=obj as Multicad.McPropertySource;
 if(source==null)source=Multicad.McPropertySource.GetPropertySource(obj);
 if(source==null)throw new InvalidOperationException("Нет источника свойств");
 bool verified=source.ID.ToOldIdPtr()==ptr;
 if(!verified)Issue="Не совпадает ID источника";
 var keys=new Dictionary<string,string>{{"Sheet","Лист"},{"SheetCount","Листов"},{"DrawingName","Наименование чертежа"},{"Designation","Обозначение"}};
 foreach(var groupName in new[]{"ObjectProperties","CustomProperties","SystemProperties"}){
 try{
 var group=(Multicad.McProperties)Get(source,groupName);
 if(group==null)continue;
 var fields=group.GetProps();
 log.AppendLine(groupName+" "+fields.Count);
 foreach(var field in fields){
 try{
 string name=field.Name,alias=field.DisplayName;
 log.AppendLine(name+" | "+alias+" | "+field.PropertyType+" | readonly="+field.IsReadOnly);
 }catch(Ex err){log.AppendLine(err.GetBaseException().Message);}
 }
 if(groupName=="ObjectProperties"&&verified)foreach(var x in fields){
 try{
 if(x.IsReadOnly||x.PropertyType!=typeof(string)||x.Name=="Designation")continue;
 string caption=Fields.Caption(x.Name,x.DisplayName);
 if(caption==null||fields.Count(y=>y.Name==x.Name)!=1)continue;
 string id="Extra:"+x.Name;
 if(x.Name=="ComplexName")id+=":"+x.DisplayName;
 string value=Read(x);
 Old[id]=value;Props[id]=x;Labels[id]=caption;
 }catch(Ex problem){log.AppendLine("Extra "+problem.GetBaseException().Message);}
 }
 foreach(var pair in keys){
 try{
 string key=pair.Key;
 if(Old.ContainsKey(key))continue;
 if(groupName!="ObjectProperties")continue;
 var matches=fields.Where(f=>Fields.Match(key,f.Name,f.DisplayName)).ToList();
 if(matches.Count!=1){log.AppendLine("Нет однозначного поля "+key);continue;}
 var field=matches[0];
 log.AppendLine("Mapping "+key+" -> "+field.Name+" | "+field.DisplayName);
 Old[key]=Read(field);
 if(verified&&!field.IsReadOnly)Props[key]=field;
 }catch(Ex err){log.AppendLine(pair.Key+" "+err.GetBaseException().Message);}
 }
 }catch(Ex err){log.AppendLine(groupName+" "+err.GetBaseException().Message);}
 }
 if(Props.ContainsKey("Designation"))Labels["Designation"]=Fields.Caption("Designation",""); log.AppendLine("Editable "+Labels.Count); Code=Val("Designation").Trim();
 log.AppendLine("Read "+string.Join(",",Old.Keys.ToArray()));
 if(!Old.ContainsKey("Sheet")&&!Old.ContainsKey("SheetCount"))Issue="Нет полей нумерации";
 }catch(Ex err){Issue="Нет доступа к СПДС";log.AppendLine(err.ToString());}
 }
 }
 class Change{
 public Sheet S; public string Key,Before,After;
 public object P{get{return S.Props[Key];}}
 public void Put(string value){
 var raw=((Multicad.McProperty)P).GetValue();object data=value;
 if(raw!=null&&!(raw is string)){if(value=="")throw new InvalidOperationException("Нельзя очистить числовое поле "+Key);
 data=Convert.ChangeType(value,raw.GetType());}
 ((Multicad.McProperty)P).SetValue(data);
 if(Read(P)!=value)throw new InvalidOperationException("Не подтверждена запись "+Key+" #"+S.Handle);}
 }
 static void EditFields(List<Sheet> sheets,Dictionary<Sheet,Dictionary<string,string>> edits){
 var work=edits.ToDictionary(p=>p.Key,p=>new Dictionary<string,string>(p.Value));
 var keys=sheets.SelectMany(s=>s.Labels.Keys).Distinct().OrderBy(k=>k=="Designation"?0:k=="Extra:Stage"?1:k.StartsWith("Extra:Complex")||k.StartsWith("Extra:Drawing")?2:k=="Extra:Enterprise"?3:4).ThenBy(k=>k).ToList();
 if(keys.Count==0){F.MessageBox.Show("Нет доступных полей.");return;}
 using(var f=new F.Form{Text="StampU   /   Поля штампов",Width=1180,Height=680,MinimumSize=new System.Drawing.Size(900,480),StartPosition=F.FormStartPosition.CenterParent}){
 var top=new F.FlowLayoutPanel{Dock=F.DockStyle.Top,Height=82,Padding=new F.Padding(8)};
 var names=keys.ToDictionary(k=>k,k=>sheets.First(s=>s.Labels.ContainsKey(k)).Labels[k]);
 var groups=keys.ToLookup(k=>sheets.Any(s=>s.Labels.ContainsKey(k)&&!string.IsNullOrWhiteSpace(work[s].ContainsKey(k)?work[s][k]:s.Val(k))));
 var used=groups[true].ToList();var empty=groups[false].ToList();
 var nav=new F.TableLayoutPanel{Dock=F.DockStyle.Left,Width=305,ColumnCount=1,RowCount=4,Padding=new F.Padding(6,0,6,0)};
 nav.ColumnStyles.Add(new F.ColumnStyle(F.SizeType.Percent,100));
 int share=used.Count==0?0:empty.Count==0?100:Math.Max(25,Math.Min(70,100*used.Count/keys.Count+15));
 Func<string,List<string>,int,int,F.ListBox> section=(label,items,row,height)=>{
 nav.RowStyles.Add(new F.RowStyle(F.SizeType.Absolute,32));
 nav.RowStyles.Add(new F.RowStyle(F.SizeType.Percent,height));
 var header=new F.Label{Text=label+"  ("+items.Count+")",Dock=F.DockStyle.Fill,TextAlign=System.Drawing.ContentAlignment.MiddleLeft,Padding=new F.Padding(7,0,0,0),BackColor=row==0?System.Drawing.Color.FromArgb(29,88,102):System.Drawing.Color.FromArgb(84,97,112),ForeColor=System.Drawing.Color.White};
 var list=new F.ListBox{Dock=F.DockStyle.Fill,IntegralHeight=false,HorizontalScrollbar=true,BorderStyle=F.BorderStyle.FixedSingle,Enabled=items.Count>0,Visible=items.Count>0};
 foreach(var id in items)list.Items.Add(names[id]);
 nav.Controls.Add(header,0,row);nav.Controls.Add(list,0,row+1);return list;};
 var upper=section("Используемые поля",used,0,share);
 var lower=section("Неиспользуемые поля",empty,2,100-share);
 var current=new F.Label{Width=362,Height=27,TextAlign=System.Drawing.ContentAlignment.MiddleLeft,AutoEllipsis=true};
 var copy=new F.Button{Text="Значение строки всем",Width=180,Height=27};
 var reset=new F.Button{Text="Сбросить поле",Width=142,Height=27};
 var info=new F.Label{AutoSize=true,Margin=new F.Padding(4,8,0,0)};
 top.Controls.AddRange(new F.Control[]{current,copy,reset,info});top.SetFlowBreak(reset,true);
 var g=new F.DataGridView{Dock=F.DockStyle.Fill,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,MultiSelect=false,AutoSizeRowsMode=F.DataGridViewAutoSizeRowsMode.AllCells,BackgroundColor=System.Drawing.Color.White,AutoSizeColumnsMode=F.DataGridViewAutoSizeColumnsMode.Fill};
 g.DefaultCellStyle.WrapMode=F.DataGridViewTriState.True;
 string[] heads={"ID","Лист до правки","Графа СПДС","Было","Новое значение"};
 for(int i=0;i<5;i++){g.Columns.Add("f"+i,heads[i]);var c=g.Columns[i];c.FillWeight=new[]{55,70,150,240,260}[i];c.ReadOnly=i!=4;c.SortMode=F.DataGridViewColumnSortMode.NotSortable;}
 var bottom=new F.FlowLayoutPanel{Dock=F.DockStyle.Bottom,Height=50,Padding=new F.Padding(6),FlowDirection=F.FlowDirection.RightToLeft};
 var ok=new F.Button{Text="К просмотру",Width=135,Height=30};
 var cancel=new F.Button{Text="Отмена",Width=105,Height=30,DialogResult=F.DialogResult.Cancel};
 bottom.Controls.AddRange(new F.Control[]{ok,cancel});f.CancelButton=cancel;
 f.Controls.Add(g);f.Controls.Add(nav);f.Controls.Add(top);f.Controls.Add(bottom);
 string key=null;
 Action update=delegate{
 int count=sheets.Count(s=>s.Labels.ContainsKey(key));
 info.Text="Доступно "+count+" из "+sheets.Count+"   •   Изменено ячеек во всех полях "+work.Values.Sum(x=>x.Count)+"   •   Запись только после «Применить»";
 for(int i=0;i<sheets.Count;i++)g.Rows[i].Cells[4].Style.BackColor=!sheets[i].Labels.ContainsKey(key)?System.Drawing.Color.Gainsboro:work[sheets[i]].ContainsKey(key)?System.Drawing.Color.LightCyan:System.Drawing.Color.White;
 };
 Action show=delegate{
 g.Rows.Clear();
 foreach(var s in sheets){
 bool can=s.Labels.ContainsKey(key);
 int i=g.Rows.Add(s.Handle,s.Val("Sheet"),can?s.Labels[key]:"Недоступно",s.Val(key),work[s].ContainsKey(key)?work[s][key]:s.Val(key));
 g.Rows[i].Cells[4].ReadOnly=!can;
 }
 update();
 };
 Action<Sheet,string> put=(s,v)=>{if(v==s.Val(key))work[s].Remove(key);else work[s][key]=v;};
 g.CellEndEdit+=(sender,e)=>{if(e.RowIndex>=0&&e.ColumnIndex==4){var s=sheets[e.RowIndex];if(s.Labels.ContainsKey(key))put(s,Convert.ToString(g.Rows[e.RowIndex].Cells[4].Value));update();}};
 Action<F.ListBox,F.ListBox,List<string>> select=(list,other,items)=>{
 int idx=list.SelectedIndex;if(idx<0)return;
 g.EndEdit();other.ClearSelected();key=items[idx];current.Text=names[key];show();
 };
 upper.SelectedIndexChanged+=delegate{select(upper,lower,used);};
 lower.SelectedIndexChanged+=delegate{select(lower,upper,empty);};
 copy.Click+=delegate{
 g.EndEdit();if(g.CurrentCell==null)return;var source=sheets[g.CurrentCell.RowIndex];
 if(!source.Labels.ContainsKey(key))return;
 string value=work[source].ContainsKey(key)?work[source][key]:source.Val(key);
 var dest=sheets.Where(s=>s.Labels.ContainsKey(key)).ToList();
 if(F.MessageBox.Show(f,names[key]+"\n"+(value==""?"Очистить графу":"Установить значение «"+value+"»")+" во всех доступных штампах ("+dest.Count+")?","StampU",F.MessageBoxButtons.YesNo,F.MessageBoxIcon.Question,F.MessageBoxDefaultButton.Button2)!=F.DialogResult.Yes)return;
 foreach(var s in dest)put(s,value);show();
 };
 reset.Click+=delegate{g.EndEdit();foreach(var s in sheets)work[s].Remove(key);show();};
 ok.Click+=delegate{if(g.EndEdit())f.DialogResult=F.DialogResult.OK;};
 if(used.Count>0)upper.SelectedIndex=0;else lower.SelectedIndex=0;
 if(f.ShowDialog(F.Form.ActiveForm)==F.DialogResult.OK)foreach(var s in sheets)edits[s]=work[s];
 }}

 static List<Change> Preview(List<Sheet> sheets,string logPath,bool partial){
 using(var form=new F.Form{Text="StampU   /   Проверка комплекта",Width=1190,Height=580,MinimumSize=new System.Drawing.Size(890,410),StartPosition=F.FormStartPosition.CenterParent}){
 var top=new F.FlowLayoutPanel{Dock=F.DockStyle.Top,Height=78,Padding=new F.Padding(8)};
 var nums=new F.CheckBox{Text="Нумеровать",Checked=true,AutoSize=true};
 var start=new F.NumericUpDown{Minimum=1,Maximum=99999,Width=65};
 var total=new F.CheckBox{Text="Пересчитать «Листов»",Checked=true,AutoSize=true};
 var first=new F.CheckBox{Text="Только на первом",Checked=false,AutoSize=true};
 var titles=new F.CheckBox{Text="Заменить наименования",AutoSize=true};
 var status=new F.Label{AutoSize=true,ForeColor=System.Drawing.Color.DarkSlateBlue,Margin=new F.Padding(4,8,2,2)};
 top.Controls.AddRange(new F.Control[]{nums,new F.Label{Text="Начать с",AutoSize=true,Margin=new F.Padding(5,6,0,0)},start,total,first,titles,status});top.SetFlowBreak(titles,true);
 var grid=new F.DataGridView{Dock=F.DockStyle.Fill,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,AutoSizeRowsMode=F.DataGridViewAutoSizeRowsMode.AllCells,BackgroundColor=System.Drawing.Color.White,AutoSizeColumnsMode=F.DataGridViewAutoSizeColumnsMode.Fill};
 grid.DefaultCellStyle.WrapMode=F.DataGridViewTriState.True;
 string[] heads={"ID","Обозначение","Было № / всего","Лист","Листов","В штампе","Предложение • можно править","Проверка"};
 for(int i=0;i<heads.Length;i++){grid.Columns.Add("c"+i,heads[i]);var c=grid.Columns[i];c.FillWeight=new[]{55,130,79,55,61,195,220,165}[i];c.ReadOnly=i!=6;c.SortMode=F.DataGridViewColumnSortMode.NotSortable;}
 foreach(var s in sheets)grid.Rows.Add(s.Handle,s.Code,s.Val("Sheet")+" / "+s.Val("SheetCount"),"","",s.Val("DrawingName"),s.Title==""?s.Val("DrawingName"):s.Title,s.Issue!=""?s.Issue:s.Note);
 var bottom=new F.FlowLayoutPanel{Dock=F.DockStyle.Bottom,Height=52,Padding=new F.Padding(8),FlowDirection=F.FlowDirection.RightToLeft};
 var cancel=new F.Button{Text="Закрыть",DialogResult=F.DialogResult.Cancel,Width=110,Height=30};
 var save=new F.Button{Text="Применить…",Width=135,Height=30};
 var diag=new F.Button{Text="Диагностика",Width=125,Height=30};
 diag.Click+=delegate{F.MessageBox.Show("Журнал свойств СПДС\n"+logPath);};
 var edit=new F.Button{Text="Поля штампов…",Width=180,Height=30};
 var edits=sheets.ToDictionary(s=>s,s=>new Dictionary<string,string>());
 bottom.Controls.AddRange(new F.Control[]{cancel,save,edit,diag});
 form.Controls.Add(grid);form.Controls.Add(top);form.Controls.Add(bottom);form.CancelButton=cancel;
 bool mixed=sheets.Select(s=>s.Code).Distinct(StringComparer.OrdinalIgnoreCase).Count()>1;
 bool unknown=sheets.Any(s=>s.Code=="");
 var changes=new List<Change>();
 Action refresh=delegate{
 changes.Clear();
 int extra=edits.Values.Sum(x=>x.Count);
 edit.Text="Поля штампов…"+(extra>0?" ("+extra+")":"");
 bool different=sheets.Select(s=>edits[s].ContainsKey("Designation")?edits[s]["Designation"].Trim():s.Code).Distinct(StringComparer.OrdinalIgnoreCase).Count()>1;
 bool blocked=mixed||partial||different;first.Enabled=total.Checked;start.Enabled=nums.Checked;
 for(int i=0;i<sheets.Count;i++){
 var s=sheets[i];var r=grid.Rows[i];var n=Logic.Numbers(i,sheets.Count,(int)start.Value,first.Checked);
 r.Cells[3].Value=nums.Checked?n[0]:s.Val("Sheet");r.Cells[4].Value=total.Checked?n[1]:s.Val("SheetCount");
 r.Cells[1].Value=edits[s].ContainsKey("Designation")?edits[s]["Designation"]:s.Code;
 string warning=s.Issue;
 foreach(var kv in edits[s]){
 if(kv.Key=="Designation"&&string.IsNullOrWhiteSpace(kv.Value))warning+=" Пустой шифр";
 changes.Add(new Change{S=s,Key=kv.Key,Before=s.Val(kv.Key),After=kv.Value});
 }
 foreach(string k in new[]{"Sheet","SheetCount","DrawingName"}){
 int index=k=="Sheet"?3:k=="SheetCount"?4:6;
 if(!(index==3?nums.Checked:index==4?total.Checked:titles.Checked))continue;
 string next=Convert.ToString(r.Cells[index].Value);
 if(index==6&&string.IsNullOrWhiteSpace(next))continue;
 if(!s.Old.ContainsKey(k)||(!s.Props.ContainsKey(k)&&next!=s.Val(k)))warning+=" Нет доступа к "+k;
 else if(next!=s.Val(k))changes.Add(new Change{S=s,Key=k,Before=s.Val(k),After=next});}
 if(warning!="")blocked=true;
 r.Cells[7].Value=warning!=""?warning:s.Note;r.DefaultCellStyle.BackColor=warning!=""?System.Drawing.Color.MistyRose:System.Drawing.Color.White;
 }
 status.Text="Выбрано: "+sheets.Count+"   •   Изменений: "+changes.Count+"   •   "+(partial?"Есть наложения или пропущенные форматы":mixed?"Разные шифры. Выберите один раздел":different?"Задайте единый шифр комплекта":blocked?"Запись недоступна. См. диагностику":unknown?"Шифр не прочитан. Сверьте комплект":"Порядок по рядам слева направо");
 save.Enabled=!blocked&&changes.Count>0;
 };
 edit.Click+=delegate{grid.EndEdit();EditFields(sheets,edits);refresh();}; nums.CheckedChanged+=delegate{refresh();};total.CheckedChanged+=delegate{refresh();};first.CheckedChanged+=delegate{refresh();};titles.CheckedChanged+=delegate{refresh();};
 start.ValueChanged+=delegate{if(start.Value>1)total.Checked=false;refresh();};
 grid.CellEndEdit+=delegate{refresh();};grid.CellBeginEdit+=delegate{if(titles.Checked)save.Enabled=true;};
 save.Click+=delegate{grid.EndEdit();refresh();if(!save.Enabled)return;
 if(edits.Values.Any(x=>x.Count>0)){
 using(var review=new F.Form{Text="Проверка изменений перед записью",Width=940,Height=500,StartPosition=F.FormStartPosition.CenterParent}){
 var list=new F.DataGridView{Dock=F.DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,AutoSizeRowsMode=F.DataGridViewAutoSizeRowsMode.AllCells,AutoSizeColumnsMode=F.DataGridViewAutoSizeColumnsMode.Fill};
 list.DefaultCellStyle.WrapMode=F.DataGridViewTriState.True;
 foreach(string h in new[]{"ID","Графа","Было","Станет"})list.Columns.Add(h,h);
 list.Columns[0].FillWeight=35;
 foreach(var ch in changes)list.Rows.Add(ch.S.Handle,ch.S.Labels.ContainsKey(ch.Key)?ch.S.Labels[ch.Key]:ch.Key=="Sheet"?"Лист":ch.Key=="SheetCount"?"Листов":"Наименование изображений",ch.Before,ch.After==""?"[очистить]":ch.After);
 var bar=new F.FlowLayoutPanel{Dock=F.DockStyle.Bottom,Height=45,FlowDirection=F.FlowDirection.RightToLeft};
 var back=new F.Button{Text="Назад",DialogResult=F.DialogResult.Cancel,Width=110,Height=32};
 bar.Controls.Add(back);bar.Controls.Add(new F.Button{Text="Далее…",DialogResult=F.DialogResult.OK,Width=110,Height=32});
 review.Controls.Add(list);review.Controls.Add(bar);review.CancelButton=back;
 if(review.ShowDialog(form)!=F.DialogResult.OK)return;
 }}
 if(F.MessageBox.Show(form,"Изменить полей: "+changes.Count+". "+(total.Checked?"Выделение считается полным комплектом. "+(first.Checked?"Графа «Листов» на остальных листах будет очищена. ":""):"")+(unknown?"Шифр не подтверждён. ":"")+"\nДля первого запуска используйте копию DWG. Продолжить?","StampU",F.MessageBoxButtons.YesNo,F.MessageBoxIcon.Question,F.MessageBoxDefaultButton.Button2)==F.DialogResult.Yes)form.DialogResult=F.DialogResult.OK;};
 refresh();return A.ShowModalDialog(form)==F.DialogResult.OK?changes:null;
 }}

 [CommandMethod("ШТАМП",CommandFlags.Modal)]
 [CommandMethod("STAMPU",CommandFlags.Modal)]
 public void Run(){Execute(false);}
 [CommandMethod("STAMPUCHECK",CommandFlags.Modal)]
 public void Check(){Execute(true);}
 static void Execute(bool inspect){
 var doc=A.DocumentManager.MdiActiveDocument;var db=doc.Database;var ed=doc.Editor;
 string logPath=Path.Combine(Path.GetTempPath(),"StampU_"+Guid.NewGuid().ToString("N")+".txt");
 var log=new StringBuilder("StampU 1.0.2  "+DateTime.Now+Environment.NewLine);
 try{
 if(!db.TileMode){A.ShowAlertDialog("Откройте вкладку Модель.");return;}
 List<ObjectId> ids=new List<ObjectId>();
 if(inspect){using(var tx=db.TransactionManager.StartOpenCloseTransaction()){var model=(BlockTableRecord)tx.GetObject(db.CurrentSpaceId,OpenMode.ForRead);foreach(ObjectId oid in model)if(oid.ObjectClass.DxfName.IndexOf("FORMAT",StringComparison.OrdinalIgnoreCase)>=0)ids.Add(oid);}}
 else{
 var sel=ed.GetSelection(new PromptSelectionOptions{MessageForAdding="\nВыберите форматы СПДС одного раздела за линии штампов или секущей рамкой и нажмите Enter: "});
 if(sel.Status!=PromptStatus.OK)return;
 ids=sel.Value.GetObjectIds().Distinct().ToList();}
 ed.WriteMessage("\nStampU • Проверка форматов СПДС…"); var sheets=new List<Sheet>();var texts=new List<Label>();bool partial=false;
 
 using(var tr=db.TransactionManager.StartOpenCloseTransaction()){
 foreach(var g in ids.GroupBy(o=>o.ObjectClass.DxfName))log.AppendLine(g.Key+" "+g.Count());
 foreach(var oid in ids){
 string type=oid.ObjectClass.DxfName.ToUpperInvariant();
 if(!type.Contains("SPDSFORMAT")&&!type.Contains("SPDS_FORMAT"))continue;
 try{
 var e=(Entity)tr.GetObject(oid,OpenMode.ForRead);
 var ext=e.GeometricExtents;var p=ext.MinPoint;var q=ext.MaxPoint;
 if(q.X<=p.X||q.Y<=p.Y)throw new InvalidOperationException("Пустой габарит");
 var s=new Sheet{Id=oid,Handle=oid.Handle.ToString(),Box=new Frame(p.X,p.Y,q.X-p.X,q.Y-p.Y)};
 log.AppendLine("#"+s.Handle+" "+type+" "+s.Box.W+" x "+s.Box.H);
 try{s.Probe(e,log);}catch(Ex ex){s.Issue="MultiCAD недоступен";log.AppendLine(ex.ToString());}
 if(oid.ObjectClass.DxfName=="ACAD_PROXY_ENTITY"||((LayerTableRecord)tr.GetObject(e.LayerId,OpenMode.ForRead)).IsLocked)s.Issue="Слой заблокирован";
 sheets.Add(s);
 }catch(Ex e){partial=true;log.AppendLine(e.Message);}
 }
 if(sheets.Count==0){File.WriteAllText(logPath,log.ToString());A.ShowAlertDialog("Форматы СПДС не найдены. Выберите линии сетки штампа, а не только контур печати.\n"+logPath);return;}
 var ms=(BlockTableRecord)tr.GetObject(db.CurrentSpaceId,OpenMode.ForRead);
 foreach(ObjectId id in ms){
 string type=id.ObjectClass.DxfName;
 if(type!="TEXT"&&type!="MTEXT"&&type!="SPDSTABLE2")continue;
 try{
 var e=(Entity)tr.GetObject(id,OpenMode.ForRead);
 if(!e.Visible)continue;
 var layer=(LayerTableRecord)tr.GetObject(e.LayerId,OpenMode.ForRead);if(layer.IsFrozen||layer.IsOff)continue;
 var t=e as DBText;var m=e as MText;
 if(t!=null)texts.Add(new Label{X=t.Position.X,Y=t.Position.Y,H=t.Height,Text=t.TextString.Trim()});
 else if(m!=null)texts.Add(new Label{X=m.Location.X,Y=m.Location.Y,H=m.TextHeight,Text=m.Text.Trim()});
 else{var bb=e.GeometricExtents;texts.Add(new Label{X=(bb.MinPoint.X+bb.MaxPoint.X)/2,Y=(bb.MinPoint.Y+bb.MaxPoint.Y)/2,Table=true,Text=""});}
 }catch(Ex err){log.AppendLine(type+" "+err.Message);}
 }
 }
 var order=Frame.Order(sheets.Select(s=>s.Box).ToList());
 if(order.Count!=sheets.Count)partial=true;
 foreach(var s in sheets){
 foreach(var other in sheets.Where(x=>x!=s)){
 var a=s.Box;var b=other.Box;
 if(Math.Min(a.X+a.W,b.X+b.W)-Math.Max(a.X,b.X)>.05*Math.Min(a.W,b.W)&&Math.Min(a.Top,b.Top)-Math.Max(a.Y,b.Y)>.05*Math.Min(a.H,b.H))partial=true;}
 s.Title=Logic.Suggest(s.Box,texts,out s.Note);
 }
 sheets=sheets.OrderBy(s=>order.IndexOf(s.Box)).ToList();
 File.WriteAllText(logPath,log.ToString(),Encoding.UTF8);
 ed.WriteMessage("\nStampU • Диагностика: "+logPath);
 int readable=sheets.Count(x=>x.Old.ContainsKey("Sheet")&&x.Old.ContainsKey("SheetCount"));
 int enabled=sheets.Count(x=>x.Issue==""&&x.Props.ContainsKey("Sheet")&&x.Props.ContainsKey("SheetCount"));
 int named=sheets.Count(x=>x.Old.ContainsKey("DrawingName"));
 var summary=string.Format("Форматов: {0}. Поля нумерации прочитаны: {1}. Доступны для проверки записи: {2}. Названий прочитано: {3}.",sheets.Count,readable,enabled,named);
 File.AppendAllText(logPath,"\r\n"+summary+"\r\n"+string.Join("\r\n",sheets.Select(x=>x.Handle+"  "+x.Issue+"  "+string.Join(",",x.Props.Keys.ToArray()))));
 ed.WriteMessage("\nПроверка завершена. "+summary+"\n"); if(inspect){ed.WriteMessage("Без изменений.");return;}
 var changes=Preview(sheets,logPath,partial);if(changes==null||changes.Count==0)return;
 if(A.DocumentManager.MdiActiveDocument!=doc)throw new InvalidOperationException("Сменился документ");
 foreach(var c in changes)if(c.S.Id.IsErased||Read(c.P)!=c.Before)throw new InvalidOperationException("Данные изменились. Повторите выбор.");
 var applied=new List<Change>();
 try{
 using(var tr=db.TransactionManager.StartTransaction()){
 foreach(var c in changes){applied.Add(c);c.Put(c.After);}
 foreach(var c in changes)if(Read(c.P)!=c.After)throw new InvalidOperationException("Проверка записи не пройдена");
 tr.Commit();}
 }catch(Ex write){
 bool restored=true;applied.Reverse();
 foreach(var c in applied)try{if(Read(c.P)!=c.Before)c.Put(c.Before);}catch(Ex){restored=false;}
 throw new InvalidOperationException(write.GetBaseException().Message+(restored?"\nЗапись прервана. Сверьте исходные значения.":"\nВозможна частичная запись! Не сохраняйте без проверки."));}
 ed.Regen();ed.WriteMessage("\nStampU • Проверено изменённых полей: "+changes.Count+". DWG не сохранён.");
 }catch(Ex e){try{File.AppendAllText(logPath,"\r\n"+e.ToString());}catch(Ex){}A.ShowAlertDialog("StampU • "+e.Message+"\n"+logPath);}
 }
}
}
