package cn.fieldlink.snap;
import android.app.*;
import android.graphics.*;
import android.graphics.drawable.*;
import android.view.*;
import android.widget.*;

final class Look {
 static final String[] names={"华西绿","图纸白","夜景墨","经典青"};
 static int head(int i){return new int[]{0xff007a37,Color.WHITE,0xff09251f,0xff006e62}[i];}
 static int text(int i){return i==1?0xff007a37:Color.WHITE;}
 static void init(Main a){
  int k=a.look=Sync.prefs(a).getInt("look",0);
  if(k==3){a.bg=0xffeef7f7;return;}
  a.bg=k==2?0xff0d211e:k==1?0xfffdfefc:0xfff0f5f1;
  a.card=k==2?0xff19342d:Color.WHITE;
  a.ink=k==2?0xfff1fff7:0xff192a21;
  a.muted=k==2?0xffb8d0c5:0xff4c6255;
  a.teal=k==2?0xff88e8ae:0xff007a37;
  a.action=k==2?0xff006f34:0xff007a37;
 }
 static void landscape(Canvas c,float w,float h){
  Paint p=new Paint(3);
  c.save();c.scale(w/320,h/146);
  p.setShader(new LinearGradient(42,28,276,105,new int[]{0xff074946,0xff287970,0xffb7d6bc},null,Shader.TileMode.CLAMP));
  c.drawRect(0,0,320,146,p);p.setShader(null);
  c.save();c.translate(235,44);c.scale(h*320/(146*w),1);
  p.setColor(0x24ffdfa0);c.drawCircle(0,0,22,p);p.setColor(0xffffd69b);c.drawCircle(0,0,17,p);c.restore();
  {Path q=new Path();q.moveTo(98,94);q.quadTo(139,76,161,61);q.quadTo(183,46,186,59);q.quadTo(193,67,201,58);q.quadTo(209,49,219,53);q.quadTo(230,64,245,55);q.quadTo(259,50,265,40);q.quadTo(271,30,276,38);q.quadTo(289,55,320,43);q.lineTo(320,110);q.lineTo(98,110);q.close();p.setStyle(Paint.Style.FILL);p.setStrokeWidth(0);p.setColor(0xff78a99a);c.drawPath(q,p);}
  {Path q=new Path();q.moveTo(80,94);q.quadTo(146,89,166,72);q.cubicTo(185,54,182,72,192,68);q.cubicTo(202,64,203,60,212,71);q.quadTo(232,88,280,65);q.lineTo(320,90);q.lineTo(320,118);q.lineTo(80,118);q.close();p.setStyle(Paint.Style.FILL);p.setStrokeWidth(0);p.setColor(0xff478b81);c.drawPath(q,p);}
  p.setShader(new LinearGradient(0,65,0,105,0x00def3da,0xffc4ddc4,Shader.TileMode.CLAMP));c.drawRect(0,65,320,110,p);p.setShader(null);
  {Path q=new Path();q.moveTo(168,105);q.cubicTo(203,87,221,98,245,79);q.cubicTo(269,60,261,75,270,66);q.cubicTo(279,57,280,69,292,52);q.quadTo(310,29,320,32);q.lineTo(320,110);q.close();p.setStyle(Paint.Style.FILL);p.setStrokeWidth(0);p.setColor(0xff286e68);c.drawPath(q,p);}
  {Path q=new Path();q.moveTo(188,107);q.quadTo(252,91,277,80);q.quadTo(302,69,305,63);q.lineTo(320,56);q.lineTo(320,126);q.close();p.setStyle(Paint.Style.FILL);p.setStrokeWidth(0);p.setColor(0xff155452);c.drawPath(q,p);}
  {Path q=new Path();q.moveTo(95,99);q.quadTo(194,98,320,116);q.lineTo(320,146);q.lineTo(95,146);q.close();p.setStyle(Paint.Style.FILL);p.setStrokeWidth(0);p.setColor(0xff9bc5af);c.drawPath(q,p);}
  {Path q=new Path();q.moveTo(187,105);q.lineTo(225,105);q.moveTo(216,109);q.lineTo(247,109);q.moveTo(201,114);q.lineTo(225,114);q.moveTo(241,117);q.lineTo(254,117);q.moveTo(178,54);q.lineTo(227,54);q.moveTo(217,49);q.lineTo(251,49);p.setStyle(Paint.Style.STROKE);p.setStrokeWidth(1);p.setColor(0xbaffedbf);c.drawPath(q,p);}
  {Path q=new Path();q.moveTo(0,52);q.quadTo(45,59,83,83);q.quadTo(101,94,126,83);q.quadTo(148,71,165,87);q.quadTo(182,103,210,103);q.quadTo(161,109,181,116);q.quadTo(201,123,234,139);q.lineTo(263,146);q.lineTo(0,146);q.close();p.setStyle(Paint.Style.FILL);p.setStrokeWidth(0);p.setColor(0xff0b4544);c.drawPath(q,p);}
  {Path q=new Path();q.moveTo(199,146);q.quadTo(215,133,252,123);q.quadTo(274,119,295,101);q.quadTo(316,83,320,89);q.lineTo(320,146);q.close();p.setStyle(Paint.Style.FILL);p.setStrokeWidth(0);p.setColor(0xff093b3c);c.drawPath(q,p);}
  {Path q=new Path();q.moveTo(212,146);q.quadTo(229,136,253,128);q.quadTo(277,120,298,106);q.quadTo(319,92,320,95);p.setStyle(Paint.Style.STROKE);p.setStrokeWidth(.8f);p.setColor(0xfff0ce88);c.drawPath(q,p);}
  {Path q=new Path();q.moveTo(143,39);q.quadTo(148,38,151,43);q.quadTo(152,37,159,35);q.moveTo(161,30);q.quadTo(165,30,167,33);q.quadTo(169,28,173,27);q.moveTo(170,43);q.quadTo(174,43,175,46);q.quadTo(177,42,181,41);p.setStyle(Paint.Style.STROKE);p.setStrokeWidth(1.4f);p.setColor(0xff163e3b);c.drawPath(q,p);}
  {Path q=new Path();q.moveTo(209,100);q.lineTo(226,101);q.quadTo(221,105,212,103);q.close();q.moveTo(218,99);q.lineTo(218,85);q.quadTo(209,95,211,99);q.close();p.setStyle(Paint.Style.FILL);p.setStrokeWidth(0);p.setColor(0xff123e39);c.drawPath(q,p);}
  p.setShader(new LinearGradient(42,0,175,0,0xff094a48,0x00094a48,Shader.TileMode.CLAMP));c.drawRect(0,0,175,146,p);c.restore();
 }
 static void skyline(Canvas c,float w,float h,int k){
  Paint p=new Paint(3);c.save();c.scale(w/240,h/80);
  int ink=k==1?0xff277562:0xffffe2a7;
  p.setColor(ink);c.save();c.translate(157,31);c.scale(Math.min(1,h*3/w),Math.min(1,w/(3*h)));c.drawCircle(0,0,16,p);c.restore();
  {Path q=new Path();q.moveTo(53,66);q.quadTo(83,62,101,45);q.quadTo(119,28,122,43);q.quadTo(126,48,133,43);q.quadTo(140,38,145,44);q.quadTo(157,59,208,66);q.close();p.setStyle(Paint.Style.FILL);p.setStrokeWidth(0);p.setColor(k==1?0xffbfdccf:0x50c8eee0);c.drawPath(q,p);}
  {Path q=new Path();q.moveTo(93,68);q.quadTo(137,63,151,51);q.quadTo(165,39,167,47);q.quadTo(174,48,184,38);q.quadTo(194,28,199,40);q.quadTo(204,52,235,68);q.close();p.setStyle(Paint.Style.FILL);p.setStrokeWidth(0);p.setColor(k==1?0xff519582:0x99c8eee0);c.drawPath(q,p);}
  {Path q=new Path();q.moveTo(10,55);q.lineTo(63,55);q.cubicTo(76,55,76,43,66,43);q.cubicTo(58,43,58,50,63,50);q.moveTo(32,48);q.lineTo(48,48);q.cubicTo(46,39,52,33,61,34);q.cubicTo(68,18,92,23,91,39);q.quadTo(102,36,105,45);q.moveTo(45,62);q.lineTo(108,62);q.moveTo(138,71);q.lineTo(195,71);q.moveTo(177,58);q.lineTo(229,58);p.setStyle(Paint.Style.STROKE);p.setStrokeWidth(1.8f);p.setColor(ink);c.drawPath(q,p);}
  c.restore();
 }
 static Drawable surface(Main a,int fill,int stroke,int radius){
  GradientDrawable g=new GradientDrawable();g.setColor(fill);g.setCornerRadius(a.dp(radius));g.setStroke(a.dp(1),stroke);return g;
 }
 static View header(Main a,int k,String name,String sub,boolean wide){
  return new View(a){
   {setContentDescription(name+" "+sub);}
   protected void onDraw(Canvas c){
    Paint p=new Paint(3);int w=getWidth(),h=getHeight();
    c.drawColor(head(k));float left=a.dp(16);
    c.save();c.translate(w*.46f,h*.13f);skyline(c,w*.54f,h*.87f,k);c.restore();
    p.setColor(text(k));p.setTypeface(Typeface.DEFAULT_BOLD);p.setTextSize(a.dp(wide?23:18));c.drawText(name,left,h*.48f,p);
    p.setTypeface(Typeface.DEFAULT);p.setTextSize(a.dp(12));c.drawText(sub,left,h*.76f,p);
    if(k==1){p.setColor(0xff007a37);c.drawRect(0,h-a.dp(2),w,h,p);}
   }
  };
 }
 static void choose(Main a){
  ScrollView scroll=new ScrollView(a);LinearLayout l=a.box(false);scroll.addView(l);int m=a.dp(15);l.setPadding(m,m,m,0);
  AlertDialog d=new AlertDialog.Builder(a).setTitle("主题风格").setView(scroll).setNegativeButton("取消",null).create();
  for(int i=0;i<names.length;i++){
   final int k=i;
   View v=header(a,k,names[k],(a.look==k?"当前主题":"点击应用"),false);
   v.setOnClickListener(b->{d.dismiss();if(a.look!=k){Sync.prefs(a).edit().putInt("look",k).apply();a.recreate();}});
   LinearLayout.LayoutParams lp=new LinearLayout.LayoutParams(-1,a.dp(78));lp.bottomMargin=a.dp(10);l.addView(v,lp);
  }
  d.show();
 }
}




