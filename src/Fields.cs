using System.Text.RegularExpressions;
public static class Fields {
 public static bool Match(string key,string name,string label){
 if(key=="DrawingName")return name=="Drawing type"&&(label=="Наименование изображений"||label=="Наименование чертежа");
 return key==name&&(key=="Sheet"||key=="SheetCount"||key=="Designation");
 }
 public static string Caption(string name,string label){
 switch(name){
 case "Designation":return "Шифр — Обозначение документа";
 case "Stage":return "Стадия";
 case "ComplexName":return label=="Наименование предприятия"?"Объект — "+label:label+" (ComplexName)"; case "DrawingName":return label+" (DrawingName)"; case "DrawingName1":return "Раздел — "+label;
 case "Enterprise":return "Наименование организации";
 }
 if(Regex.IsMatch(name,@"^(?:(?:Author|Control|Add\.subject[2-4]?)(?:\(date\)|\(sign\))?|Add\.subject\(sign\)[2-4]|Add\.text[2-6]?|Change(?:Date|Doc|Nr|Sector|Sheet|Sign)[1-4]|Name [1-6]|Role[12]|Instead#|Original#|Sign&date 1|PageNumber)$"))return label;
 return null;
 }
}
