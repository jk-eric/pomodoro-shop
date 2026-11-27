using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;

namespace PomodoroShop
{
    internal static class BadgeArt
    {
        internal static Bitmap Thumbnail(Image original,int size) {
            var bmp=new Bitmap(size,size,PixelFormat.Format32bppArgb);
            using(var g=Graphics.FromImage(bmp)) {
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                float ratio=Math.Min((float)size/original.Width,(float)size/original.Height);
                float w=ratio*original.Width,h=ratio*original.Height;
                g.DrawImage(original,(size-w)/2,(size-h)/2,w,h);
            }
            return bmp;
        }
        internal static byte[] Import(string path) {
            if(new FileInfo(path).Length>32*1024*1024) throw new InvalidDataException(Locale.T("请选择小于 32 MB 的图片。", "Choose an image smaller than 32 MB."));
            using(var input=File.OpenRead(path))
            using(var original=Image.FromStream(input,true,false)) {
                if((long)original.Width*original.Height>64000000) throw new InvalidDataException(Locale.T("图片尺寸太大，请先缩小再导入。", "Reduce the image dimensions and try again."));
                using(var bmp=Thumbnail(original,192))
                using(var bytes=new MemoryStream()) { bmp.Save(bytes,ImageFormat.Png);return bytes.ToArray(); }
            }
        }
        internal static Bitmap Get(Item item,int size) {
            string id=item.Id=="flower" || item.Id=="harvest" ? item.Id : "seed";
            using(var source=item.Artwork!=null && item.Artwork.Length>0 ? new MemoryStream(item.Artwork) :
                Assembly.GetExecutingAssembly().GetManifestResourceStream("badge."+id+".png"))
            using(var original=Image.FromStream(source)) return Thumbnail(original,size);
        }
    }
}
