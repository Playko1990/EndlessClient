using System;
using AutomaticTypeMapper;
using EOLib.IO.Map;

namespace EndlessClient.Rendering.Map
{
    [AutoMappedType]
    public class MapRenderDistanceCalculator : IMapRenderDistanceCalculator
    {
        // Floor of 40 tiles so a large window still visits NPCs and players at the screen edge.
        private const int DEFAULT_BOUNDS_DISTANCE = 40;
        private readonly IClientWindowSizeProvider _clientWindowSizeProvider;

        public MapRenderDistanceCalculator(IClientWindowSizeProvider clientWindowSizeProvider)
        {
            _clientWindowSizeProvider = clientWindowSizeProvider;
        }

        public MapRenderBounds CalculateRenderBounds(EOLib.Domain.Character.Character character, IMapFile currentMap)
        {
            var width = Math.Max(_clientWindowSizeProvider.Width, 640);
            var height = Math.Max(_clientWindowSizeProvider.Height, 480);
            var zoom = Math.Max(EndlessClient.Rendering.WorldCamera.Zoom, 0.05f);

            // Legacy window-scaled range (fixed 22 tiles when the window cannot resize).
            var legacyX = (int)Math.Ceiling((_clientWindowSizeProvider.Resizable ? width / 640.0 : 1) * DEFAULT_BOUNDS_DISTANCE);
            var legacyY = (int)Math.Ceiling((_clientWindowSizeProvider.Resizable ? width / 320.0 : 1) * DEFAULT_BOUNDS_DISTANCE);

            // Tiles that can still appear after world zoom, plus room for tall NPC sprites.
            var visibleTilesX = (int)Math.Ceiling(width / (2.0 * zoom) / 32.0) + 14;
            var visibleTilesY = (int)Math.Ceiling(height / (2.0 * zoom) / 16.0) + 14;

            var boundsDistanceX = Math.Max(legacyX, visibleTilesX);
            var boundsDistanceY = Math.Max(legacyY, visibleTilesY);

            var firstRow = Math.Max(character.RenderProperties.MapY - boundsDistanceY, 0);
            var lastRow = Math.Min(character.RenderProperties.MapY + boundsDistanceY, currentMap.Properties.Height);
            var firstCol = Math.Max(character.RenderProperties.MapX - boundsDistanceX, 0);
            var lastCol = Math.Min(character.RenderProperties.MapX + boundsDistanceX, currentMap.Properties.Width);

            return new MapRenderBounds(firstRow, lastRow, firstCol, lastCol);
        }
    }
}
