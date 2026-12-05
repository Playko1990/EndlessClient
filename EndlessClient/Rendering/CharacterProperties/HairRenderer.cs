using EndlessClient.Rendering.Metadata.Models;
using EndlessClient.Rendering.Sprites;
using EOLib.Domain.Character;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace EndlessClient.Rendering.CharacterProperties
{
    public class HairRenderer : BaseCharacterPropertyRenderer
    {
        private readonly ISpriteSheet _hairSheet;
        private readonly ISpriteSheet _skinSheet;
        private readonly HairRenderLocationCalculator _hairRenderLocationCalculator;
        private readonly SkinRenderLocationCalculator _skinRenderLocationCalculator;

        public override bool CanRender => _hairSheet.HasTexture && _renderProperties.HairStyle != 0;

        public HairRenderer(CharacterRenderProperties renderProperties,
                            ISpriteSheet hairSheet,
                            ISpriteSheet skinSheet)
            : base(renderProperties)
        {
            _hairSheet = hairSheet;
            _skinSheet = skinSheet;
            _hairRenderLocationCalculator = new HairRenderLocationCalculator(_renderProperties);
            _skinRenderLocationCalculator = new SkinRenderLocationCalculator(_renderProperties);
        }

        public override void Render(SpriteBatch spriteBatch, Rectangle parentCharacterDrawArea, WeaponMetadata weaponMetadata)
        {
            var drawLoc = _hairRenderLocationCalculator.CalculateDrawLocationOfCharacterHair(
                _hairSheet.SourceRectangle, parentCharacterDrawArea, weaponMetadata.Ranged);

            Render(spriteBatch, _hairSheet, drawLoc);
        }
    }
}
