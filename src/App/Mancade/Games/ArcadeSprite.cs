using System.Drawing;

namespace ArpitaApp.Mancade
{
    /// <summary>Draws a Mancade PNG or horizontal strip into a logical destination.</summary>
    internal static class ArcadeSprite
    {
        public static void Draw(Graphics g, Image image, Rectangle dest, int frame, int artW, int artH)
        {
            if (image == null || dest.Width <= 0 || dest.Height <= 0) return;
            int fw = artW > 0 && image.Width >= artW ? artW : image.Width;
            int fh = artH > 0 && image.Height >= artH ? System.Math.Min(artH, image.Height) : image.Height;
            int frames = System.Math.Max(1, image.Width / fw);
            int i = frame % frames;
            if (i < 0) i += frames;
            g.DrawImage(image, dest, i * fw, 0, fw, fh, GraphicsUnit.Pixel);
        }
    }
}
