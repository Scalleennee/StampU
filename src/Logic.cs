using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
namespace StampU {
public class Label {
 public double X,Y,H;
 public string Text;
 public bool Table;
}
public static class Logic {
 public static string[] Numbers(int index,int count,int start,bool firstOnly){
 if(count<1||index<0||index>=count||start<1)throw new ArgumentException();
 return new[]{count==1&&start==1?"":(start+index).ToString(),firstOnly&&index>0?"":count.ToString()};
 }
 public static string Clean(string t){
 return Regex.Replace(Regex.Replace(t,@"\s+"," ").Trim(),@"\s*\(\s*(?:М\s*)?\d+\s*:\s*\d+\s*\)\s*\.?$","",RegexOptions.IgnoreCase).TrimEnd(' ','.');
 }
 public static bool In(Frame f,Label l){return l.X>=f.X&&l.Y>=f.Y&&l.X<f.X+f.W&&l.Y<f.Top;}
 public static string Suggest(Frame f,List<Label> items,out string note){
 var local=items.Where(l=>In(f,l)).ToList();
 var candidates=local.Where(l=>!l.Table&&l.H>0&&l.Text.Length>2&&l.Text.Length<180&&
 (f.Scale==0||l.H/f.Scale>=2.4)&&Regex.IsMatch(l.Text,@"^(?:план|планы|схема|схемы|разрез|разрезы|вид|виды|фасад|фасады|узел|узлы|фрагмент|сечение|эскиз|поз\.?|профиль|общие данные|ситуационный план|разбивочный план|монтажная схема|аксонометрическая схема|опалубочный чертеж|опалубочный чертёж)(?:\s|$)",RegexOptions.IgnoreCase)).OrderByDescending(l=>l.Y).ToList();
 var all=new List<string>();
 while(candidates.Count>0){
 var a=candidates[0];var row=candidates.Where(l=>a.Y-l.Y<=a.H*1.3).OrderBy(l=>l.X).ToList();
 foreach(var l in row){candidates.Remove(l);all.Add(Clean(l.Text));}}
 int tables=local.Count(l=>l.Table);
 note=(f.Scale==0?"Масштаб неизвестен. ":"")+(tables>0?"Таблиц СПДС: "+tables+". ":"");
 if(all.Count==0){note+=tables>0?"Проверьте отдельный лист таблиц":"Без замены названия";return "";}
 if(all.Any(s=>s.Equals("Общие данные",StringComparison.OrdinalIgnoreCase)))return "Общие данные";
 note+="Сверьте заголовки";
 return string.Join(". ",all.Distinct(StringComparer.OrdinalIgnoreCase));
 }
}
}
