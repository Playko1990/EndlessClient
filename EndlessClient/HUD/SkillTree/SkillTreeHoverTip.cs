using System;
using EndlessClient.HUD;
using EOLib.Graphics;
using EOLib.Shared;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using XNAControls;

namespace EndlessClient.HUD.SkillTree
{
    public class SkillTreeHoverTip : XNAControl
    {
        private readonly Texture2D _background;
        private readonly HudScaledLabel _title;
        private readonly HudScaledLabel _body;

        public SkillTreeHoverTip()
        {
            Visible = false;
            _background = new Texture2D(Game.GraphicsDevice, 1, 1);
            _background.SetData(new[] { Color.FromNonPremultiplied(18, 14, 10, 235) });

            _title = new HudScaledLabel(Constants.FontSize08, 1f)
            {
                ForeColor = Color.White,
                TextAlign = LabelAlignment.MiddleLeft
            };
            _title.SetParentControl(this);

            _body = new HudScaledLabel(Constants.FontSize08, 1f)
            {
                ForeColor = ColorConstants.LightGrayText,
                TextAlign = LabelAlignment.MiddleLeft
            };
            _body.SetParentControl(this);
        }

        public override void Initialize()
        {
            _title.Initialize();
            _body.Initialize();
            base.Initialize();
        }

        public void Show(SkillTreePanelMember member)
        {
            _title.Text = SkillTreePanelMember.GetDisplayName(member.Stat);
            _body.Text = SkillTreePanelMember.GetHoverInfo(member.Stat);
            _title.ResizeToText();
            _body.ResizeToText();

            var width = Math.Max(_title.DrawArea.Width, _body.DrawArea.Width) + 10;
            var height = _title.DrawArea.Height + _body.DrawArea.Height + 8;
            var cell = member.DrawArea;
            var panel = ImmediateParent?.DrawArea ?? Rectangle.Empty;

            var x = cell.Right + 6;
            var y = cell.Y;
            if (panel.Width > 0 && x + width > panel.Width)
                x = cell.X - width - 6;
            if (x < 2)
                x = 2;
            if (panel.Height > 0 && y + height > panel.Height)
                y = Math.Max(2, panel.Height - height - 2);

            DrawArea = new Rectangle(x, y, width, height);
            _title.DrawArea = new Rectangle(5, 3, _title.DrawArea.Width, _title.DrawArea.Height);
            _body.DrawArea = new Rectangle(5, 3 + _title.DrawArea.Height, _body.DrawArea.Width, _body.DrawArea.Height);

            Visible = true;
            DrawOrder = 5000;
            _title.DrawOrder = 5001;
            _body.DrawOrder = 5001;
        }

        public void Hide()
        {
            Visible = false;
        }

        protected override void OnDrawControl(GameTime gameTime)
        {
            if (!Visible)
                return;

            _spriteBatch.Begin();
            _spriteBatch.Draw(_background, DrawAreaWithParentOffset, Color.White);
            _spriteBatch.End();

            base.OnDrawControl(gameTime);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _background?.Dispose();

            base.Dispose(disposing);
        }
    }
}
