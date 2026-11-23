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
        private const int SitEquipmentNudgeX = 0;
        private const int SitPantsNudgeY = -3;
        private const int SitShirtNudgeY = -4;
        private int SitShirtNudgeX => _renderProperties.IsFacing(EODirection.Down) ? 2 : -1;

        private bool EastChair =>
            _renderProperties.SitState == SitState.Chair && _renderProperties.IsFacing(EODirection.Right);

        private int ShirtNudgeY => EastChair ? SitShirtNudgeY - 4 : SitShirtNudgeY;
        private int PantsNudgeY => EastChair ? SitPantsNudgeY - 4 : SitPantsNudgeY;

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
                // Lock armor to the sit skin the same way hair does. DrawArea-only
                // bottom-align missed the skin's sit Y nudge, so chair clothes rode up
                // onto the chin with a bare waist gap.
                var skinLoc = _skinRenderLocationCalculator.CalculateDrawLocationOfCharacterSkin(
                    _skinSheet.SourceRectangle, parentCharacterDrawArea, weaponMetadata.Ranged);
                // Match the visible clothes to the visible body. The armor frame is taller
                // than the sit skin and has empty pixels under the shirt, so bitmap
                // bottom-align leaves the clothes high and the waist bare.
                if (SitLayerAlign.TryAlignToSkin(_armorSheet, _skinSheet, skinLoc, ShouldFlip, pinToHead: false, out var sitLoc))
                {
                    RenderSitShirtAndPants(spriteBatch, sitLoc);
                    return;
                }

                var drawLoc = skinLoc + GetSitOffsetsRelativeToSkin() + new Vector2(SitEquipmentNudgeX, SitPantsNudgeY);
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

        private Vector2 GetSitOffsetsRelativeToSkin()
        {
            var skin = _skinSheet.SourceRectangle;
            var armor = _armorSheet.SourceRectangle;

            var resX = (float)Math.Floor((skin.Width - armor.Width) / 2f);
            var resY = skin.Height - armor.Height;

            if (_renderProperties.SitState == SitState.Chair)
            {
                resX -= 1;
                if (_renderProperties.IsFacing(EODirection.Left, EODirection.Up))
                    resX += _renderProperties.IsFacing(EODirection.Left) ? 1 : -1;
            }
            else
            {
                resX += _renderProperties.IsFacing(EODirection.Left) ? _renderProperties.Gender
                    : _renderProperties.IsFacing(EODirection.Up) ? -_renderProperties.Gender : 0;
                resX -= _renderProperties.IsFacing(EODirection.Down, EODirection.Up)
                    ? (2 - _renderProperties.Gender)
                    : _renderProperties.Gender;

                if (_renderProperties.SitState == SitState.Floor &&
                    _renderProperties.IsFacing(EODirection.Left, EODirection.Up))
                {
                    resX += _renderProperties.IsFacing(EODirection.Left) ? 1 : -1;
                }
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
