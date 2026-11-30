using System;
using EndlessClient.Rendering.Metadata.Models;
using EndlessClient.Rendering.Sprites;
using EOLib;
using EOLib.Domain.Character;
using EOLib.Domain.Extensions;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace EndlessClient.Rendering.CharacterProperties
{
    public class ArmorRenderer : BaseCharacterPropertyRenderer
    {
        private readonly ISpriteSheet _armorSheet;
        private readonly ISpriteSheet _skinSheet;
        private readonly SkinRenderLocationCalculator _skinRenderLocationCalculator;

        // Pants stay on this nudge. The shirt is the upper half of the same armor frame.
        // East (right) was tuned first. South (down) shifts the shirt 3 pixels right of that.
        // Positive X is right, positive Y is down.
        private int SitEquipmentNudgeX => _renderProperties.IsFacing(EODirection.Left) ? 1 : 0;
        // Shoulder seam sits 1 pixel lower in every facing. Shirt stays 1 above pants.
        private const int SitPantsNudgeY = -2;
        private const int SitShirtNudgeY = -3;
        private int SitShirtNudgeX => _renderProperties.IsFacing(EODirection.Down) ? 2
            : _renderProperties.IsFacing(EODirection.Left) ? 1
            : -1;

        private bool EastChair =>
            _renderProperties.SitState == SitState.Chair && _renderProperties.IsFacing(EODirection.Right);

        // West and north drop the whole clothes sheet 3 pixels. East chair still lifts both pieces.
        private int ShirtNudgeY => EastChair ? SitShirtNudgeY - 4
            : _renderProperties.IsFacing(EODirection.Left, EODirection.Up) ? SitShirtNudgeY + 3
            : SitShirtNudgeY;
        private int PantsNudgeY => EastChair ? SitPantsNudgeY - 4
            : _renderProperties.IsFacing(EODirection.Left, EODirection.Up) ? SitPantsNudgeY + 3
            : SitPantsNudgeY;

        public override bool CanRender => _armorSheet.HasTexture && _renderProperties.ArmorGraphic != 0;

        public ArmorRenderer(CharacterRenderProperties renderProperties,
                             ISpriteSheet armorSheet,
                             ISpriteSheet skinSheet)
            : base(renderProperties)
        {
            _armorSheet = armorSheet;
            _skinSheet = skinSheet;
            _skinRenderLocationCalculator = new SkinRenderLocationCalculator(_renderProperties);
        }

        public override void Render(SpriteBatch spriteBatch, Rectangle parentCharacterDrawArea, WeaponMetadata weaponMetadata)
        {
            if (_renderProperties.SitState != SitState.Standing)
            {
                // Stock EndlessClient sit offsets. One armor sheet, no shirt/pants cut,
                // so the sleeve is not split across two pieces.
                var sitOffsets = GetStockSitOffsets(parentCharacterDrawArea.Size.ToVector2());
                var drawLoc = new Vector2(parentCharacterDrawArea.X - 2 + sitOffsets.X, parentCharacterDrawArea.Y + sitOffsets.Y);
                Render(spriteBatch, _armorSheet, drawLoc);
                return;
            }

            var offsets = GetStandingOffsets(parentCharacterDrawArea.Size.ToVector2(), weaponMetadata.Ranged);
            var drawLocStanding = new Vector2(parentCharacterDrawArea.X - 2 + offsets.X, parentCharacterDrawArea.Y + offsets.Y);
            Render(spriteBatch, _armorSheet, drawLocStanding);
        }

        private void RenderSitShirtAndPants(SpriteBatch spriteBatch, Vector2 alignedLoc)
        {
            var source = _armorSheet.SourceRectangle;
            var pantsLoc = alignedLoc + new Vector2(SitEquipmentNudgeX, PantsNudgeY);
            if (!TryGetOpaqueMidY(out var split) || split <= 0 || split >= source.Height)
            {
                Render(spriteBatch, _armorSheet, pantsLoc);
                return;
            }

            var effect = ShouldFlip ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            var shirtSource = new Rectangle(source.X, source.Y, source.Width, split);
            var pantsSource = new Rectangle(source.X, source.Y + split, source.Width, source.Height - split);
            var shirtLoc = alignedLoc + new Vector2(SitShirtNudgeX, ShirtNudgeY);

            spriteBatch.Draw(_armorSheet.SheetTexture, pantsLoc + new Vector2(0, split), pantsSource,
                Color.White, 0f, Vector2.Zero, 1f, effect, LayerDepth);

            // Shirt sits above the pants, so the cut leaves a skin-colored strip from the
            // shoulder across the lap. Repeat the shirt's last row until the pants start.
            var seam = PantsNudgeY - ShirtNudgeY;
            if (seam > 0)
            {
                var fillSource = new Rectangle(source.X, source.Y + split - 1, source.Width, 1);
                for (var i = 0; i < seam; i++)
                {
                    spriteBatch.Draw(_armorSheet.SheetTexture, shirtLoc + new Vector2(0, split + i), fillSource,
                        Color.White, 0f, Vector2.Zero, 1f, effect, LayerDepth);
                }
            }

            spriteBatch.Draw(_armorSheet.SheetTexture, shirtLoc, shirtSource,
                Color.White, 0f, Vector2.Zero, 1f, effect, LayerDepth);
        }

        private bool TryGetOpaqueMidY(out int midY)
        {
            midY = 0;
            var rect = _armorSheet.SourceRectangle;
            var data = _armorSheet.GetSourceTextureData<Color>();
            if (data.Length < rect.Width * rect.Height)
                return false;

            var minY = rect.Height;
            var maxY = -1;
            for (var y = 0; y < rect.Height; y++)
            {
                var row = y * rect.Width;
                for (var x = 0; x < rect.Width; x++)
                {
                    if (data[row + x].A <= 16)
                        continue;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                    break;
                }
            }

            if (maxY < minY)
                return false;

            // Cut through the chest. The midpoint landed on the lap, and drawing that
            // row on both the shirt and the pants looked like a second knee.
            midY = minY + Math.Max(1, (maxY - minY + 1) / 3);
            return true;
        }

        private Vector2 GetStockSitOffsets(Vector2 parentCharacterSize)
        {
            var resX = -(float)Math.Floor(Math.Abs(_armorSheet.SourceRectangle.Width - parentCharacterSize.X) / 2);
            var resY = -(float)Math.Floor(Math.Abs(_armorSheet.SourceRectangle.Height - parentCharacterSize.Y) / 2);

            if (_renderProperties.SitState == SitState.Chair)
            {
                resX -= 1;
                resY += _renderProperties.IsFacing(EODirection.Left, EODirection.Up) ? 2 : 0;
            }
            else
            {
                resX += _renderProperties.IsFacing(EODirection.Left) ? _renderProperties.Gender
                    : _renderProperties.IsFacing(EODirection.Up) ? -_renderProperties.Gender : 0;
                resX -= _renderProperties.IsFacing(EODirection.Down, EODirection.Up)
                    ? (2 - _renderProperties.Gender)
                    : _renderProperties.Gender;
                resY += _renderProperties.IsFacing(EODirection.Left, EODirection.Up) ? 12 : 9;
            }

            return new Vector2(resX, resY);
        }

        private Vector2 GetStandingOffsets(Vector2 parentCharacterSize, bool ranged)
        {
            var resX = -(float)Math.Floor(Math.Abs(_armorSheet.SourceRectangle.Width - parentCharacterSize.X) / 2);
            var resY = -(float)Math.Floor(Math.Abs(_armorSheet.SourceRectangle.Height - parentCharacterSize.Y) / 2);

            if ((_renderProperties.RenderAttackFrame == 2 && !ranged) ||
                (_renderProperties.RenderAttackFrame == 1 && ranged))
            {
                resX += _renderProperties.IsFacing(EODirection.Up, EODirection.Right) ? 4 : 0;

                if (ranged)
                {
                    var factor = _renderProperties.IsFacing(EODirection.Down, EODirection.Left) ? -1 : 1;
                    resX += _renderProperties.IsFacing(EODirection.Left, EODirection.Up)
                        ? 2 * factor
                        : 4 * factor;

                    resY += _renderProperties.IsFacing(EODirection.Down, EODirection.Right) ? 1 : 0;
                }
            }
            else
            {
                resX += 2;
            }

            resY -= (_renderProperties.IsActing(CharacterActionState.Walking) ? 4 : 3) + _renderProperties.Gender;

            return new Vector2(resX, resY);
        }
    }
}
