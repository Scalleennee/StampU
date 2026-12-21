using System;
using StampU;
using System.Collections.Generic;
using System.Linq;
class Tests{
 static int checks=0;
 static void Assert(bool b){if(!b)throw new Exception("Test "+checks);checks++;}
 static void Main(){
 foreach(int n in new[]{1,2,11,100})foreach(int start in new[]{1,7})foreach(bool first in new[]{true,false})
 for(int i=0;i<n;i++){
 var p=Logic.Numbers(i,n,start,first);
 Assert(p[0]==(n==1&&start==1?"":(i+start).ToString()));
 Assert(p[1]==(first&&i!=0?"":n.ToString()));}
 var f=new Frame(0,0,63000,29700);
 var list=new List<Frame>{new Frame(-2000,-40000,21000,29700),new Frame(63000,10,42000,29700),f,f};
 var ordered=Frame.Order(list);Assert(ordered.Count==3&&ordered[0]==f&&ordered[1]==list[1]&&ordered[2]==list[0]);
 string note;
 var labels=new List<Label>{new Label{Text="Схема армирования плиты Фп-1",X=100,Y=26000,H=500},new Label{Text="Поз. 4 (1:10)",X=9000,Y=5020,H=500},new Label{Text="Разрез 1-1",X=500,Y=5000,H=500},new Label{Text="Поз. 3 (1:10)",X=7000,Y=5010,H=500},new Label{Text="Вид А",X=64000,Y=1000,H=500},new Label{Text="",Table=true,X=500,Y=500}};
 var t=Logic.Suggest(f,labels,out note);Console.WriteLine(t);Assert(t=="Схема армирования плиты Фп-1. Разрез 1-1. Поз. 3. Поз. 4");
 Assert(Logic.Suggest(f,labels.Where(l=>l.Table).ToList(),out note)=="");
 Assert(Logic.Clean("План на отм. 0.000 (М 1:100)")=="План на отм. 0.000");Console.WriteLine(checks+" OK");}
}
