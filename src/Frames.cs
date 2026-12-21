using System;
using System.Collections.Generic;
using System.Linq;
namespace StampU {
public class Frame {
 public double X,Y,W,H;
 public int Scale;
 public string Name;
 public double Width {get{return W/Scale;}}
 public double Height {get{return H/Scale;}}
 public double Top {get{return Y+H;}}
 static readonly string[] Sizes={"A4 210 297","A3 297 420","A2 420 594","A1 594 841","A0 841 1189",
 "A4x3 297 630","A4x4 297 841","A4x5 297 1051","A4x6 297 1261","A4x7 297 1471","A4x8 297 1682","A4x9 297 1892",
 "A3x3 420 891","A3x4 420 1189","A3x5 420 1486","A3x6 420 1783","A3x7 420 2080","A2x3 594 1261","A2x4 594 1682","A2x5 594 2102","A1x3 841 1783","A1x4 841 2378"};
 public Frame(double x,double y,double w,double h){
 X=x;Y=y;W=w;H=h;
 foreach(int k in new[]{1,100,500}) foreach(string size in Sizes){
 string[] a=size.Split(' ');
 if(Math.Abs(Math.Min(w,h)/k-int.Parse(a[1]))<=0.3 && Math.Abs(Math.Max(w,h)/k-int.Parse(a[2]))<=0.3){
 Scale=k;Name=a[0];return;}}
 }
 public static List<Frame> Order(List<Frame> input){
 var all=new List<Frame>();foreach(var f in input.OrderByDescending(a=>a.Top).ThenBy(a=>a.X)){
 if(!all.Any(a=>Math.Abs(a.X-f.X)<.001 && Math.Abs(a.Y-f.Y)<.001 && Math.Abs(a.W-f.W)<.001 && Math.Abs(a.H-f.H)<.001))all.Add(f);}
 var result=new List<Frame>();
 while(all.Count>0){
 var first=all[0];var row=all.Where(a=>Math.Abs(first.Top-a.Top)<=.02*Math.Min(a.H,first.H)).OrderBy(a=>a.X).ToList();
 foreach(var f in row){result.Add(f);all.Remove(f);}}
 return result;}
}
}
