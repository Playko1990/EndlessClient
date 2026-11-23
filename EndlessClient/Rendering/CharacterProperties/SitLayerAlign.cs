using EndlessClient.Rendering.Sprites;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace EndlessClient.Rendering.CharacterProperties
{
    /// <summary>
    /// Lines sit equipment up with the sit skin's visible pixels.
    /// Bitmap edges include empty padding, which leaves hair floating and chest scraps.
    /// </summary>
    internal static class SitLayerAlign
    {
        private const byte AlphaCut = 16;
        // How far the hair's first opaque row sinks into the scalp. 0 leaves a gap; a few px covers the forehead.
        private const int ScalpOverlap = 3;

        public static bool TryAlignToSkin(ISpriteSheet layer, ISpriteSheet skin, Vector2 skinLoc, bool flip, bool pinToHead, out Vector2 drawLoc)
        {
            drawLoc = skinLoc;
            if (!TryMeasure(skin, out var skinBox) || !TryMeasure(layer, out var layerBox))
                return false;

            var skinWidth = skin.SourceRectangle.Width;
            var layerWidth = layer.SourceRectangle.Width;
            var skinCenter = SkinCenterX(skinLoc.X, skinWidth, skinBox, flip);
            var layerCenterInBitmap = (layerBox.MinX + layerBox.MaxX + 1) / 2f;
            var drawX = flip
                ? skinCenter - (layerWidth - layerCenterInBitmap)
                : skinCenter - layerCenterInBitmap;

            float drawY;
            if (pinToHead)
            {
                // Match the first visible hair pixel to the top of the sit head.
                // Aligning the hair's bottom there floats the whole style above a bald scalp.
                drawY = skinLoc.Y + skinBox.MinY - layerBox.MinY + ScalpOverlap;
            }
            else
            {
                drawY = skinLoc.Y + (skinBox.MaxY + 1) - (layerBox.MaxY + 1);
            }

            drawLoc = new Vector2(drawX, drawY);
            return true;
        }

        private static float SkinCenterX(float skinX, int skinWidth, Bounds box, bool flip)
        {
            var centerInBitmap = (box.MinX + box.MaxX + 1) / 2f;
            return flip ? skinX + skinWidth - centerInBitmap : skinX + centerInBitmap;
        }

        private static bool TryMeasure(ISpriteSheet sheet, out Bounds box)
        {
            box = default;
            if (sheet == null || !sheet.HasTexture)
                return false;

            var rect = sheet.SourceRectangle;
            if (rect.Width <= 0 || rect.Height <= 0)
                return false;

            var data = sheet.GetSourceTextureData<Color>();
            if (data.Length < rect.Width * rect.Height)
                return false;

            var minX = rect.Width;
            var minY = rect.Height;
            var maxX = -1;
            var maxY = -1;
            for (var y = 0; y < rect.Height; y++)
            {
                var row = y * rect.Width;
                for (var x = 0; x < rect.Width; x++)
                {
                    if (data[row + x].A <= AlphaCut)
                        continue;
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }

            if (maxX < minX || maxY < minY)
                return false;

            box = new Bounds(minX, minY, maxX, maxY);
            return true;
        }

        private readonly struct Bounds
        {
            public Bounds(int minX, int minY, int maxX, int maxY)
            {
                MinX = minX;
                MinY = minY;
                MaxX = maxX;
                MaxY = maxY;
            }

            public int MinX { get; }
            public int MinY { get; }
            public int MaxX { get; }
            public int MaxY { get; }
        }
    }
}
