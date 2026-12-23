using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using LogGuard;
class IconBuilder {
    static void Main(){
        int[] sizes={16,24,32,48,64,128,256};
        using(var w=new BinaryWriter(File.Create("LogGuard.ico"))){
            w.Write((short)0);w.Write((short)1);w.Write((short)sizes.Length);
            int offset=6+16*sizes.Length;
            int index=0;
            foreach(int size in sizes){
                using(var b=new Bitmap(size,size))
                using(var g=Graphics.FromImage(b))
                using(var data=new MemoryStream()){
                    UI.Prep(g);
                    UI.Box(g,0,0,size-1,size-1,size*0.22f,UI.Night,Color.Transparent);
                    UI.Glyph(g,"shield",size*.08f,size*.08f,size*.84f,UI.Cyan);
                    b.Save(data,ImageFormat.Png);
                    w.Seek(6+16*index++,SeekOrigin.Begin);
                    w.Write((byte)size);w.Write((byte)size);w.Write((short)0);
                    w.Write((short)1);w.Write((short)32);w.Write((int)data.Length);w.Write(offset);
                    w.Seek(offset,SeekOrigin.Begin);w.Write(data.ToArray());offset+=(int)data.Length;
                }
            }
        }
    }
}
