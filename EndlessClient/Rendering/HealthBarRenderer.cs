using System;
using System.Collections.Generic;
using System.Linq;
using EndlessClient.GameExecution;
using EndlessClient.Rendering.Character;
using EndlessClient.Rendering.NPC;
using EOLib.Graphics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Optional;

namespace EndlessClient.Rendering
{
    public class HealthBarRenderer : DrawableGameComponent, IHealthBarRenderer
    {
        private const int DigitWidth = 9;

        // Drawn above characters/NPCs — 2x native size for readability on large windows.
        private const float DisplayScale = 2f;

        // Screen pixels between the sprite top and the bar. Same gap for every size.
        private const int ScreenGapAboveSprite = 8;

        // One small sideways slide so two bars can both be read. A bar that covers
        // the player may move farther so it clears the body. The player bar never moves.
        private const float NpcOverlapNudgeMax = 28f;
        private const float NpcPlayerClearMax = 96f;
        private const float NpcOverlapGap = 2f;

        private static readonly object ActiveLock = new();
        private static readonly List<HealthBarRenderer> ActiveBars = new();

        private readonly IMapActor _parentReference;
        private readonly ICharacterRendererProvider _characterRendererProvider;
        private readonly IClientWindowSizeProvider _clientWindowSizeProvider;
        private readonly bool _isNpc;

        private readonly SpriteBatch _spriteBatch;
        private readonly Texture2D _sourceTexture;

        private static readonly Point _numberSpritesOffset, _healthBarSpritesOffset;
        private static readonly Rectangle _healthBarBackgroundSource;

        private Action _doneCallback;
        private bool _isMiss;
        private List<Rectangle> _numberSourceRectangles;
        private Rectangle _healthBarSourceRectangle;

        private float _frameOffset;
        private Vector2 _damageCounterPosition, _healthBarPosition;
        private Rectangle _homeStackBounds;
        private bool _registeredActive;

        static HealthBarRenderer()
        {
            _numberSpritesOffset = new Point(40, 28);
            _healthBarSpritesOffset = new Point(0, 28);
            _healthBarBackgroundSource = new Rectangle(0, 28, 40, 7);
        }

        public HealthBarRenderer(IEndlessGameProvider endlessGameProvider,
                                 INativeGraphicsManager nativeGraphicsManager,
                                 ICharacterRendererProvider characterRendererProvider,
                                 IClientWindowSizeProvider clientWindowSizeProvider,
                                 IMapActor parentReference)
            : base((Game)endlessGameProvider.Game)
        {
            _parentReference = parentReference;
            _characterRendererProvider = characterRendererProvider;
            _clientWindowSizeProvider = clientWindowSizeProvider;
            _isNpc = parentReference is INPCRenderer;

            _spriteBatch = new SpriteBatch(Game.GraphicsDevice);
            _sourceTexture = nativeGraphicsManager.TextureFromResource(GFXTypes.PostLoginUI, 58, true);

            _numberSourceRectangles = [];
            UpdateOrder = DrawOrder = 99;
            Enabled = Visible = false;
        }

        public override void Initialize()
        {
            base.Initialize();
        }

        public void SetDamage(Option<int> value, int percentHealth, Action doneCallback = null)
        {
            Enabled = Visible = true;
            _isMiss = !value.HasValue;
            _doneCallback = doneCallback;
            _frameOffset = 0;
            RegisterActive();

            _numberSourceRectangles.Clear();

            value.Match(
                some: v => _numberSourceRectangles.AddRange(
                    GetNumberSourceRectangles(v, isHeal: false)
                        .Select(x => new Rectangle(_numberSpritesOffset + x.Location, x.Size))),
                none: () => _numberSourceRectangles.Add(new Rectangle(_numberSpritesOffset + new Point(92, 0), new Point(30, 11))));

            _healthBarSourceRectangle = GetHealthBarSourceRectangle(percentHealth);
            _healthBarSourceRectangle = new Rectangle(_healthBarSpritesOffset + _healthBarSourceRectangle.Location, _healthBarSourceRectangle.Size);
        }

        public void SetHealth(int value, int percentHealth, Action doneCallback = null)
        {
            Enabled = Visible = true;
            _isMiss = false;
            _doneCallback = doneCallback;
            _frameOffset = 0;
            RegisterActive();

            _numberSourceRectangles.Clear();
            _numberSourceRectangles.AddRange(
                GetNumberSourceRectangles(value, isHeal: true)
                    .Select(x => new Rectangle(_numberSpritesOffset + x.Location, x.Size)));

            _healthBarSourceRectangle = GetHealthBarSourceRectangle(percentHealth);
            _healthBarSourceRectangle = new Rectangle(_healthBarSpritesOffset + _healthBarSourceRectangle.Location, _healthBarSourceRectangle.Size);
        }

        public override void Update(GameTime gameTime)
        {
            _frameOffset += .1f;
            if (_frameOffset > 4)
            {
                Enabled = Visible = false;
                UnregisterActive();
                _doneCallback?.Invoke();
                return;
            }

            var barW = _healthBarBackgroundSource.Width * DisplayScale;
            var barH = _healthBarBackgroundSource.Height * DisplayScale;

            // Anchor is the sprite top in map pixels. Place the bar in screen pixels
            // so a short goat and a tall witch get the same gap above the graphic.
            var width = _clientWindowSizeProvider.Width;
            var height = _clientWindowSizeProvider.Height;
            var anchor = WorldCamera.WorldToScreen(
                new Vector2(_parentReference.HorizontalCenter, _parentReference.HealthBarAnchorY),
                width, height);
            var centerX = anchor.X;
            var barTop = anchor.Y - barH - ScreenGapAboveSprite;

            var stackTop = barTop - _frameOffset * DisplayScale - barH;
            var stackBottom = barTop + barH;
            var stackHeight = stackBottom - stackTop;

            _homeStackBounds = MakeStackRect(centerX, stackTop, barW, stackHeight);
            if (_isNpc)
                centerX += NpcBarShift();

            stackTop = barTop - _frameOffset * DisplayScale - barH;

            _healthBarPosition = new Vector2(centerX - barW / 2f, barTop);

            if (_isMiss)
            {
                var missW = _numberSourceRectangles[0].Width * DisplayScale;
                _damageCounterPosition = new Vector2(centerX - missW / 2f, stackTop);
            }
            else
            {
                var digitCount = _numberSourceRectangles.Count;
                _damageCounterPosition = new Vector2(
                    centerX - (digitCount * DigitWidth * DisplayScale / 2f),
                    stackTop);
            }
        }

        /// <summary>
        /// Slide this NPC bar off the player when it covers them, then just far enough
        /// to clear another bar. The player bar is never moved.
        /// </summary>
        private float NpcBarShift()
        {
            var home = _homeStackBounds;
            var shift = ShiftToClearPlayer(home);

            lock (ActiveLock)
            {
                foreach (var other in ActiveBars)
                {
                    if (ReferenceEquals(other, this) || !other.Visible || !other.Enabled)
                        continue;

                    var theirs = other._homeStackBounds;
                    if (theirs.IsEmpty || !home.Intersects(theirs))
                        continue;

                    var dir = OverlapDirection(other);
                    var needed = dir < 0f
                        ? theirs.Left - home.Right - NpcOverlapGap
                        : theirs.Right - home.Left + NpcOverlapGap;

                    if (Math.Abs(needed) > Math.Abs(shift))
                        shift = needed;
                }
            }

            var cap = Math.Abs(ShiftToClearPlayer(home)) > 0.5f ? NpcPlayerClearMax : NpcOverlapNudgeMax;
            if (shift > cap)
                shift = cap;
            else if (shift < -cap)
                shift = -cap;

            return shift;
        }

        private float ShiftToClearPlayer(Rectangle home)
        {
            var player = _characterRendererProvider.MainCharacterRenderer;
            if (!player.HasValue)
                return 0f;

            var shift = 0f;
            player.MatchSome(renderer =>
            {
                if (ReferenceEquals(renderer, _parentReference))
                    return;

                var body = WorldRectToScreen(renderer.DrawArea);
                if (body.IsEmpty || !home.Intersects(body))
                    return;

                var away = home.Center.X >= body.Center.X ? 1f : -1f;
                var needed = away > 0f
                    ? body.Right - home.Left + NpcOverlapGap
                    : body.Left - home.Right - NpcOverlapGap;
                shift = needed;
            });

            return shift;
        }

        private Rectangle WorldRectToScreen(Rectangle world)
        {
            var width = _clientWindowSizeProvider.Width;
            var height = _clientWindowSizeProvider.Height;
            var topLeft = WorldCamera.WorldToScreen(new Vector2(world.Left, world.Top), width, height);
            var bottomRight = WorldCamera.WorldToScreen(new Vector2(world.Right, world.Bottom), width, height);
            var x = (int)Math.Floor(Math.Min(topLeft.X, bottomRight.X));
            var y = (int)Math.Floor(Math.Min(topLeft.Y, bottomRight.Y));
            var w = (int)Math.Ceiling(Math.Abs(bottomRight.X - topLeft.X));
            var h = (int)Math.Ceiling(Math.Abs(bottomRight.Y - topLeft.Y));
            return new Rectangle(x, y, Math.Max(1, w), Math.Max(1, h));
        }

        private float OverlapDirection(HealthBarRenderer other)
        {
            var mine = _parentReference.HorizontalCenter;
            var theirs = other._parentReference.HorizontalCenter;
            if (mine != theirs)
                return mine < theirs ? -1f : 1f;

            // Same column: the NPC yields and the player bar stays over the head.
            if (!_isNpc || other._isNpc)
                return GetHashCode() < other.GetHashCode() ? -1f : 1f;

            return 1f;
        }

        private static Rectangle MakeStackRect(float centerX, float stackTop, float barW, float stackHeight)
        {
            return new Rectangle(
                (int)Math.Floor(centerX - barW / 2f),
                (int)Math.Floor(stackTop),
                (int)Math.Ceiling(barW),
                (int)Math.Ceiling(Math.Max(1f, stackHeight)));
        }

        private void RegisterActive()
        {
            if (_registeredActive)
                return;

            lock (ActiveLock)
            {
                if (!_registeredActive)
                {
                    ActiveBars.Add(this);
                    _registeredActive = true;
                }
            }
        }

        private void UnregisterActive()
        {
            if (!_registeredActive)
                return;

            lock (ActiveLock)
            {
                ActiveBars.Remove(this);
                _registeredActive = false;
                _homeStackBounds = Rectangle.Empty;
            }
        }

        public override void Draw(GameTime gameTime)
        {
            _spriteBatch.Begin(samplerState: SamplerState.PointClamp);

            // Positions are already screen pixels, pinned to the sprite top.
            var numberOrigin = _damageCounterPosition;
            var barOrigin = _healthBarPosition;

            var numberNdx = 0;
            foreach (var numberSource in _numberSourceRectangles)
            {
                var dest = new Rectangle(
                    (int)(numberOrigin.X + numberNdx * DigitWidth * DisplayScale),
                    (int)numberOrigin.Y,
                    (int)(numberSource.Width * DisplayScale),
                    (int)(numberSource.Height * DisplayScale));
                _spriteBatch.Draw(_sourceTexture, dest, numberSource, Color.White);
                numberNdx++;
            }

            var barBgDest = new Rectangle(
                (int)barOrigin.X,
                (int)barOrigin.Y,
                (int)(_healthBarBackgroundSource.Width * DisplayScale),
                (int)(_healthBarBackgroundSource.Height * DisplayScale));
            _spriteBatch.Draw(_sourceTexture, barBgDest, _healthBarBackgroundSource, Color.White);

            var barFillDest = new Rectangle(
                (int)barOrigin.X,
                (int)barOrigin.Y,
                (int)(_healthBarSourceRectangle.Width * DisplayScale),
                (int)(_healthBarSourceRectangle.Height * DisplayScale));
            _spriteBatch.Draw(_sourceTexture, barFillDest, _healthBarSourceRectangle, Color.White);

            _spriteBatch.End();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                UnregisterActive();
                _spriteBatch.Dispose();
            }

            base.Dispose(disposing);
        }

        private static IEnumerable<Rectangle> GetNumberSourceRectangles(int value, bool isHeal)
        {
            var yCoord = isHeal ? 11 : 0;

            var digits = value.ToString();
            for (int i = 0; i < digits.Length; ++i)
            {
                int next = int.Parse($"{digits[i]}");
                yield return new Rectangle(next * DigitWidth, yCoord, 8, 11);
            }
        }

        private static Rectangle GetHealthBarSourceRectangle(int percentHealth)
        {
            // width of health bar is 40
            // percent -> pixels: (percentHealth / 100) * 40
            const double HealthBarFactor = .4;

            if (percentHealth >= 50)
                return new Rectangle(0, 7, (int)Math.Round(percentHealth * HealthBarFactor), 7);
            else if (percentHealth >= 25)
                return new Rectangle(0, 14, (int)Math.Round(percentHealth * HealthBarFactor), 7);
            else
                return new Rectangle(0, 21, (int)Math.Round(percentHealth * HealthBarFactor), 7);
        }
    }

    public interface IHealthBarRenderer : IDrawable, IGameComponent, IDisposable
    {
        void SetDamage(Option<int> value, int percentHealth, Action doneCallback = null);

        void SetHealth(int value, int percentHealth, Action doneCallback = null);
    }
}
