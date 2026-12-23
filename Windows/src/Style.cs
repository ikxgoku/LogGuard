using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace LogGuard {
    internal static class UI {
        public static readonly Color Night=C(0x0A1321), Panel=C(0x122339), Soft=C(0x192E46), Edge=C(0x2A4059),
            White=C(0xF3F8FF), Muted=C(0xA7BDD5), Cyan=C(0x4CDEEA), Gold=C(0xFFC561), Red=C(0xFF8085), Green=C(0x68E3B7);
        public static Color C(int rgb){return Color.FromArgb(255,(rgb>>16)&255,(rgb>>8)&255,rgb&255);}
        public static Font FontPx(float size,bool bold=false){
            return new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
        }
        public static void Prep(Graphics g){
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            g.PixelOffsetMode=PixelOffsetMode.HighQuality;
        }
        public static void Text(Graphics g,string text,float x,float y,float w,float h,float size,Color color,
            bool bold=false,bool wrap=false,StringAlignment align=StringAlignment.Near){
            using(var f=FontPx(size,bold))
            using(var b=new SolidBrush(color))
            using(var fmt=new StringFormat()){
                fmt.LineAlignment=StringAlignment.Center;fmt.Alignment=align;
                fmt.Trimming=StringTrimming.EllipsisCharacter;
                if(!wrap)fmt.FormatFlags=StringFormatFlags.NoWrap;
                g.DrawString(text,f,b,new RectangleF(x,y,w,h),fmt);
            }
        }
        public static GraphicsPath Round(float x,float y,float w,float h,float radius){
            float d=radius*2;
            var path=new GraphicsPath();
            path.AddArc(x,y,d,d,180,90);path.AddArc(x+w-d,y,d,d,270,90);
            path.AddArc(x+w-d,y+h-d,d,d,0,90);path.AddArc(x,y+h-d,d,d,90,90);
            path.CloseFigure();return path;
        }
        public static void Box(Graphics g,float x,float y,float w,float h,float r,Color fill,Color edge){
            using(var path=Round(x,y,w,h,r))
            using(var b=new SolidBrush(fill))
            using(var p=new Pen(edge,1)){
                g.FillPath(b,path);if(edge.A>0)g.DrawPath(p,path);
            }
        }
        public static void Dot(Graphics g,float x,float y,float r,Color c){
            using(var b=new SolidBrush(c))g.FillEllipse(b,x-r,y-r,2*r,2*r);
        }
        public static void Rule(Graphics g,float x,float y,float w,Color c,float width=1){
            using(var p=new Pen(c,width))g.DrawLine(p,x,y,x+w,y);
        }
        public static void Glyph(Graphics g,string name,float x,float y,float size,Color c){
            var save=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(size/24,size/24);
            using(var p=new Pen(c,1.8f){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round}){
                switch(name){
                    case "shield":
                        using(var s=new GraphicsPath()){
                            s.AddLines(new[]{new Point(2,5),new Point(12,1),new Point(22,5),new Point(22,11)});
                            s.AddBezier(22,11,22,17,18,20,12,23);s.AddBezier(12,23,6,20,2,17,2,11);s.CloseFigure();
                            using(var b=new SolidBrush(Color.FromArgb(26,c)))g.FillPath(b,s);
                            g.DrawPath(p,s);
                        }
                        g.DrawLines(p,new[]{new Point(5,12),new Point(9,12),new Point(11,8),new Point(14,16),new Point(16,12),new Point(19,12)});break;
                    case "user":
                        g.DrawEllipse(p,7,2,10,10);
                        g.DrawArc(p,3,14,18,14,180,180);break;
                    case "pc":
                        g.DrawRectangle(p,2,3,20,14);g.DrawLine(p,12,17,12,21);
                        g.DrawLine(p,7,21,17,21);break;
                    case "scan":
                        for(int i=0;i<4;i++){
                            g.DrawLine(p,3,8,3,3);g.DrawLine(p,3,3,8,3);
                            g.TranslateTransform(24,0);g.RotateTransform(90);
                        }
                        g.DrawLine(p,2,12,22,12);break;
                    case "clock":g.DrawEllipse(p,2,2,20,20);g.DrawLines(p,new[]{new Point(12,6),new Point(12,12),new Point(16,14)});break;
                    case "lock":
                        g.DrawArc(p,7,2,10,12,180,180);g.DrawLine(p,7,8,7,10);g.DrawLine(p,17,8,17,10);
                        g.DrawRectangle(p,4,10,16,11);g.DrawLine(p,12,14,12,17);break;
                    case "list":
                        foreach(int j in new[]{5,12,19}){g.DrawLine(p,8,j,21,j);g.DrawLine(p,3,j,4,j);}break;
                    case "ok":g.DrawEllipse(p,2,2,20,20);g.DrawLines(p,new[]{new Point(7,12),new Point(10,15),new Point(17,8)});break;
                    case "alert":g.DrawEllipse(p,2,2,20,20);g.DrawLine(p,12,7,12,13);g.DrawLine(p,12,17,12,17.1f);break;
                    case "save":
                        g.DrawLine(p,12,2,12,15);g.DrawLines(p,new[]{new Point(7,10),new Point(12,15),new Point(17,10)});
                        g.DrawLines(p,new[]{new Point(3,16),new Point(3,21),new Point(21,21),new Point(21,16)});break;
                    case "file":g.DrawRectangle(p,5,2,14,20);g.DrawLine(p,8,9,16,9);g.DrawLine(p,8,14,14,14);break;
                    case "next":case "prev":
                        int u=name=="next"?1:-1;
                        g.DrawLines(p,new[]{new Point(12-u*3,5),new Point(12+u*4,12),new Point(12-u*3,19)});break;
                }
            }
            g.Restore(save);
        }
        public static void Radar(Graphics g,float x,float y,float scale){
            var save=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(scale,scale);
            for(int i=126;i>0;i-=3) Dot(g,0,0,i,Color.FromArgb(3,Cyan));
            for(int i=0;i<60;i++){
                double a=i*Math.PI/30;
                float dx=(float)Math.Cos(a),dy=(float)Math.Sin(a);
                using(var pen=new Pen(Color.FromArgb(i%5==0?145:60,Cyan),1))
                    g.DrawLine(pen,dx*119,dy*119,dx*(i%5==0?126:122),dy*(i%5==0?126:122));
            }
            using(var p=new Pen(Color.FromArgb(65,Cyan),1)){
                foreach(int r in new[]{45,68,91,112})g.DrawEllipse(p,-r,-r,r*2,r*2);
                g.DrawLine(p,-140,0,140,0);g.DrawLine(p,0,-130,0,130);
            }
            for(int i=1;i<=50;i++)
                using(var b=new SolidBrush(Color.FromArgb(2+i,Cyan)))g.FillPie(b,-111,-111,222,222,-83+i,1.3f);
            using(var line=new Pen(Color.FromArgb(170,Cyan),1.4f))g.DrawLine(line,0,0,93,-60);
            foreach(var point in new[]{new PointF(-73,-54),new PointF(-54,41),new PointF(82,39),new PointF(64,-42)}){
                Dot(g,point.X,point.Y,9,Color.FromArgb(40,Cyan));Dot(g,point.X,point.Y,3.6f,Cyan);
            }
            Dot(g,0,0,44,C(0x103346));Glyph(g,"shield",-27,-27,54,Cyan);
            g.Restore(save);
        }
    }

    internal class ActionButton : Button {
        public bool Primary;
        public Color? Highlight;
        public string Glyph;
        bool over;
        public ActionButton(string caption, string glyph, EventHandler click, bool primary=false){
            Text=caption;Glyph=glyph;Primary=primary;Cursor=Cursors.Hand;FlatStyle=FlatStyle.Flat;
            FlatAppearance.BorderSize=0;Click+=click;UseVisualStyleBackColor=false;
            SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
        }
        protected override void OnMouseEnter(EventArgs e){over=true;Invalidate();base.OnMouseEnter(e);}
        protected override void OnMouseLeave(EventArgs e){over=false;Invalidate();base.OnMouseLeave(e);}
        protected override void OnPaint(PaintEventArgs e){
            Graphics g=e.Graphics;UI.Prep(g);g.Clear(BackColor);
            float s=Height/(Primary?48f:38f);
            Color fill=Primary?(over?UI.C(0x83F4FB):UI.Cyan):(over?UI.Soft:UI.Panel);
            Color ink=Primary?UI.Night:UI.White;
            if(Highlight.HasValue){ink=Highlight.Value;fill=UI.Soft;}
            if(!Enabled){fill=UI.Soft;ink=UI.Muted;}
            UI.Box(g,1,1,Width-2,Height-2,8*s,fill,Highlight??(Primary?Color.Transparent:UI.Edge));
            if(Focused && ShowFocusCues)UI.Box(g,3,3,Width-6,Height-6,6*s,Color.Transparent,Primary?UI.Night:UI.Cyan);
            float size=(Primary?16:14)*s;
            float offset=0;
            if(!String.IsNullOrEmpty(Glyph)){
                using(var f=UI.FontPx(size,true)){
                    float icon=(Primary?21:18)*s;
                    float tw=Text==""?0:g.MeasureString(Text,f).Width+7*s;
                    UI.Glyph(g,Glyph,(Width-icon-tw)/2,(Height-icon)/2,icon,ink);
                    offset=icon+7*s;
                }
            }
            if(Text!="")UI.Text(g,Text,offset,0,Width-offset,Height,size,ink,true,false,StringAlignment.Center);
        }
    }
}
