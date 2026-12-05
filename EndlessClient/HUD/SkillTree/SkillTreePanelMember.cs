using System;
using EndlessClient.HUD;
using EndlessClient.UIControls;
using EOLib.Domain.Character;
using EOLib.Graphics;
using EOLib.Shared;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using XNAControls;

namespace EndlessClient.HUD.SkillTree
{
    public class SkillTreePanelMember : XNAControl
    {
        // Matches Active Spells panel grid on PostLoginUI #62 (8x2 = 16 boxes).
        public const int GridColumns = 8;
        public const int NativeCellOriginX = 101;
        public const int NativeCellOriginY = 9;
        public const int NativeCellWidth = 45;
        public const int NativeCellHeight = 52;

        private static readonly Color GaugeEmpty = new Color(40, 28, 16, 180);
        private static readonly Color GaugeFill = new Color(70, 150, 55, 230);
        private static readonly Color GaugeMaxed = new Color(210, 170, 40, 240);
        private static readonly Color ChainColor = new Color(210, 190, 140, 230);
        private static readonly Color GoldCostColor = new Color(255, 220, 90, 255);

        private readonly bool _resizable;
        private readonly XNALabel _nameLabel;
        private readonly XNALabel _rankLabel;
        private readonly XNALabel _bonusLabel;
        private readonly XNALabel _goldCostLabel;
        private readonly ClickableArea _clickArea;
        private readonly Texture2D _pixel;

        private int _rank;
        private bool _canTrain;
        private bool _isMaxed;
        private bool _isLocked;
        private int _goldCost;

        public SkillTreeStat Stat { get; }

        public event EventHandler TrainClicked;

        public SkillTreePanelMember(INativeGraphicsManager nativeGraphicsManager, SkillTreeStat stat, int gridSlot, bool resizable = false)
        {
            Stat = stat;
            _resizable = resizable;

            PlaceInGridSlot(gridSlot);

            var pad = HudUiMetrics.Scale(2, resizable);
            var innerWidth = Math.Max(8, DrawArea.Width - pad * 2);
            var font = HudUiMetrics.ShouldEnlargeHud(resizable) ? Constants.FontSize10 : Constants.FontSize08;

            _nameLabel = new XNALabel(font)
            {
                AutoSize = false,
                DrawArea = new Rectangle(pad, pad, innerWidth, HudUiMetrics.Scale(12, resizable)),
                ForeColor = ColorConstants.LightGrayText,
                TextAlign = LabelAlignment.MiddleCenter,
                Text = GetDisplayName(stat)
            };
            _nameLabel.SetParentControl(this);

            _rankLabel = new XNALabel(font)
            {
                AutoSize = false,
                DrawArea = new Rectangle(pad, HudUiMetrics.Scale(14, resizable), innerWidth, HudUiMetrics.Scale(12, resizable)),
                ForeColor = ColorConstants.LightGrayText,
                TextAlign = LabelAlignment.MiddleCenter,
                Text = $"0/{SkillTreeFormulas.GetMaxRank(stat)}"
            };
            _rankLabel.SetParentControl(this);

            _bonusLabel = new XNALabel(font)
            {
                AutoSize = false,
                DrawArea = new Rectangle(pad, HudUiMetrics.Scale(26, resizable), innerWidth, HudUiMetrics.Scale(12, resizable)),
                ForeColor = ColorConstants.LightGrayText,
                TextAlign = LabelAlignment.MiddleCenter,
                Text = string.Empty
            };
            _bonusLabel.SetParentControl(this);

            var gauge = GaugeArea();
            _goldCostLabel = new XNALabel(font)
            {
                AutoSize = false,
                DrawArea = gauge,
                ForeColor = GoldCostColor,
                TextAlign = LabelAlignment.MiddleCenter,
                Text = string.Empty,
                Visible = false
            };
            _goldCostLabel.SetParentControl(this);

            // Full-cell hit target so labels don't block training clicks.
            _clickArea = new ClickableArea(new Rectangle(0, 0, DrawArea.Width, DrawArea.Height));
            _clickArea.OnMouseDown += (_, _) =>
            {
                if (_canTrain || _isLocked)
                    TrainClicked?.Invoke(this, EventArgs.Empty);
            };
            _clickArea.SetParentControl(this);

            _pixel = new Texture2D(Game.GraphicsDevice, 1, 1);
            _pixel.SetData(new[] { Color.White });

            _ = nativeGraphicsManager;
        }

        public override void Initialize()
        {
            _nameLabel.Initialize();
            _rankLabel.Initialize();
            _bonusLabel.Initialize();
            _goldCostLabel.Initialize();
            _clickArea.Initialize();
            base.Initialize();
        }

        public void UpdateDisplay(int rank, string bonusText, bool canTrain, bool isLocked = false, int goldCost = 0)
        {
            var maxRank = SkillTreeFormulas.GetMaxRank(Stat);
            _rank = Math.Max(0, Math.Min(rank, maxRank));
            _isMaxed = _rank >= maxRank;
            _isLocked = isLocked;
            _goldCost = Math.Max(0, goldCost);
            _canTrain = !_isLocked && canTrain && !_isMaxed;

            _rankLabel.Text = $"{_rank}/{maxRank}";
            _goldCostLabel.Visible = _isLocked;
            _goldCostLabel.Text = _isLocked ? $"{_goldCost}g" : string.Empty;
            _goldCostLabel.ForeColor = GoldCostColor;

            if (_isLocked)
            {
                _bonusLabel.Text = "LOCKED";
                _bonusLabel.ForeColor = GoldCostColor;
                _rankLabel.ForeColor = ColorConstants.LightGrayText;
            }
            else if (_isMaxed)
            {
                _bonusLabel.Text = "MAXED";
                _bonusLabel.ForeColor = GaugeMaxed;
                _rankLabel.ForeColor = GaugeMaxed;
            }
            else
            {
                _bonusLabel.Text = bonusText;
                _bonusLabel.ForeColor = ColorConstants.LightGrayText;
                _rankLabel.ForeColor = ColorConstants.LightGrayText;
            }
        }

        protected override void OnDrawControl(GameTime gameTime)
        {
            _spriteBatch.Begin();
            DrawGauge();
            if (_isLocked)
                DrawChainLock();
            _spriteBatch.End();

            base.OnDrawControl(gameTime);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _pixel?.Dispose();

            base.Dispose(disposing);
        }

        private void DrawGauge()
        {
            var area = GaugeArea();
            var abs = new Rectangle(
                DrawAreaWithParentOffset.X + area.X,
                DrawAreaWithParentOffset.Y + area.Y,
                area.Width,
                area.Height);

            _spriteBatch.Draw(_pixel, abs, GaugeEmpty);

            if (_isLocked)
            {
                // Gold cost sits in the progress box with no chain over it.
                return;
            }

            if (_rank <= 0)
                return;

            var maxRank = Math.Max(1, SkillTreeFormulas.GetMaxRank(Stat));
            var fillWidth = Math.Max(1, (int)Math.Round(abs.Width * (_rank / (double)maxRank)));
            var fill = new Rectangle(abs.X, abs.Y, fillWidth, abs.Height);
            _spriteBatch.Draw(_pixel, fill, _isMaxed ? GaugeMaxed : GaugeFill);
        }

        private void DrawChainLock()
        {
            var cell = DrawAreaWithParentOffset;
            var gauge = GaugeArea();
            var gaugeTop = cell.Y + gauge.Y;
            var gaugeBottom = gaugeTop + gauge.Height;

            // Two chain strokes as an X across the skill box, stopping clear of the gold gauge.
            DrawChainSegment(cell.X + 3, cell.Y + 3, cell.Right - 3, gaugeTop - 2);
            DrawChainSegment(cell.Right - 3, cell.Y + 3, cell.X + 3, gaugeTop - 2);
            DrawChainSegment(cell.X + 3, gaugeBottom + 2, cell.Right - 3, cell.Bottom - 3);
            DrawChainSegment(cell.Right - 3, gaugeBottom + 2, cell.X + 3, cell.Bottom - 3);
        }

        private void DrawChainSegment(int x0, int y0, int x1, int y1)
        {
            var dx = x1 - x0;
            var dy = y1 - y0;
            var steps = Math.Max(1, Math.Max(Math.Abs(dx), Math.Abs(dy)));
            for (var i = 0; i <= steps; i++)
            {
                var t = i / (float)steps;
                var x = (int)Math.Round(x0 + dx * t);
                var y = (int)Math.Round(y0 + dy * t);
                var link = new Rectangle(x - 1, y - 1, 3, 3);
                _spriteBatch.Draw(_pixel, link, ChainColor);
            }
        }

        private Rectangle GaugeArea()
        {
            var padX = HudUiMetrics.Scale(3, _resizable);
            var y = HudUiMetrics.Scale(38, _resizable);
            var h = Math.Max(4, HudUiMetrics.Scale(10, _resizable));
            return new Rectangle(padX, y, Math.Max(4, DrawArea.Width - padX * 2), h);
        }

        public Rectangle GetGaugeScreenArea()
        {
            var area = GaugeArea();
            return new Rectangle(
                DrawAreaWithParentOffset.X + area.X,
                DrawAreaWithParentOffset.Y + area.Y,
                area.Width,
                area.Height);
        }

        public string GetGoldCostText() => _isLocked ? $"{_goldCost}g" : string.Empty;

        private void PlaceInGridSlot(int slot)
        {
            var col = slot % GridColumns;
            var row = slot / GridColumns;
            var x = HudUiMetrics.Scale(NativeCellOriginX + col * NativeCellWidth, _resizable);
            var y = HudUiMetrics.Scale(NativeCellOriginY + row * NativeCellHeight, _resizable);
            var w = HudUiMetrics.Scale(NativeCellWidth - 2, _resizable);
            var h = HudUiMetrics.Scale(NativeCellHeight - 2, _resizable);
            DrawArea = new Rectangle(x, y, w, h);
        }

        public static string GetDisplayName(SkillTreeStat stat) => stat switch
        {
            SkillTreeStat.CritChance => "Crit Chance",
            SkillTreeStat.CritDamage => "Crit Damage",
            SkillTreeStat.MoveSpeed => "Move Speed",
            SkillTreeStat.AttackSpeed => "Atk Speed",
            SkillTreeStat.GoldDrop => "Gold Drop",
            SkillTreeStat.ExpGain => "Exp Gain",
            SkillTreeStat.Luck => "Luck",
            SkillTreeStat.MaxHP => "Max HP",
            SkillTreeStat.HeavyDamage => "Heavy Dmg",
            SkillTreeStat.MaxTP => "Max TP",
            SkillTreeStat.SpellAttack => "Spell Atk",
            SkillTreeStat.PetDamage => "Pet Dmg",
            SkillTreeStat.PetHeal => "Pet Heal",
            SkillTreeStat.InstanceKill => "Get Instance Killed",
            SkillTreeStat.SpellPower => "Spell Dmg",
            SkillTreeStat.SpellHeal => "Spell Heal",
            _ => stat.ToString()
        };

        public static string GetHoverInfo(SkillTreeStat stat)
        {
            var per = GetBonusAmount(stat, 1);
            var max = FormatBonusAmount(stat, SkillTreeFormulas.GetMaxRank(stat));
            var rate = IsFlatBonus(stat) ? $"+{per:0} per point" : $"+{per:0.##}% per point";
            return $"{GetEffect(stat)} {rate}, up to {max}.";
        }

        public static string FormatBonus(SkillTreeStat stat, int rank)
        {
            if (rank <= 0)
                return GetBonusHint(stat);

            return FormatBonusAmount(stat, rank);
        }

        private static string GetEffect(SkillTreeStat stat) => stat switch
        {
            SkillTreeStat.CritChance => "Chance to land a critical hit.",
            SkillTreeStat.CritDamage => "Critical hits deal more damage.",
            SkillTreeStat.MoveSpeed => "Walk faster.",
            SkillTreeStat.AttackSpeed => "Attack faster.",
            SkillTreeStat.GoldDrop => "More gold from kills.",
            SkillTreeStat.ExpGain => "More experience from kills.",
            SkillTreeStat.Luck => "Better chance at rare drops.",
            SkillTreeStat.MaxHP => "Raises maximum health.",
            SkillTreeStat.HeavyDamage => "Chance of a heavier hit.",
            SkillTreeStat.MaxTP => "Raises maximum TP.",
            SkillTreeStat.SpellAttack => "On melee hit, chance to cast a random learned attack spell.",
            SkillTreeStat.PetDamage => "Your pet deals more damage.",
            SkillTreeStat.PetHeal => "Your pet heals for more.",
            SkillTreeStat.InstanceKill => "Chance to instantly finish an enemy.",
            SkillTreeStat.SpellPower => "Spells deal more damage.",
            SkillTreeStat.SpellHeal => "Spells heal for more.",
            _ => "Skill tree bonus."
        };

        private static string FormatBonusAmount(SkillTreeStat stat, int rank)
        {
            var amount = GetBonusAmount(stat, rank);
            return IsFlatBonus(stat) ? $"+{amount:0}" : $"+{amount:0.##}%";
        }

        private static string GetBonusHint(SkillTreeStat stat)
        {
            var per = GetBonusAmount(stat, 1);
            return IsFlatBonus(stat) ? $"+{per:0}/pt" : $"+{per:0.##}%/pt";
        }

        private static bool IsFlatBonus(SkillTreeStat stat) =>
            stat is SkillTreeStat.PetDamage or SkillTreeStat.PetHeal or SkillTreeStat.SpellHeal;

        private static double GetBonusAmount(SkillTreeStat stat, int rank) => stat switch
        {
            SkillTreeStat.CritChance => Math.Min(SkillTreeFormulas.CritChanceCapPercent, rank * SkillTreeFormulas.CritChancePercentPerRank),
            SkillTreeStat.CritDamage => Math.Min(SkillTreeFormulas.CritDamageCapPercent, rank * SkillTreeFormulas.CritDamagePercentPerRank),
            SkillTreeStat.MoveSpeed => Math.Min(SkillTreeFormulas.MoveSpeedCapPercent, rank * SkillTreeFormulas.MoveSpeedPercentPerRank),
            SkillTreeStat.AttackSpeed => Math.Min(SkillTreeFormulas.AttackSpeedCapPercent, rank * SkillTreeFormulas.AttackSpeedPercentPerRank),
            SkillTreeStat.GoldDrop => Math.Min(SkillTreeFormulas.GoldDropCapPercent, rank * SkillTreeFormulas.GoldDropPercentPerRank),
            SkillTreeStat.ExpGain => Math.Min(SkillTreeFormulas.ExpGainCapPercent, rank * SkillTreeFormulas.ExpGainPercentPerRank),
            SkillTreeStat.Luck => Math.Min(SkillTreeFormulas.LuckCapPercent, rank * SkillTreeFormulas.LuckPercentPerRank),
            SkillTreeStat.MaxHP => Math.Min(SkillTreeFormulas.MaxHpCapPercent, rank * SkillTreeFormulas.MaxHpPercentPerRank),
            SkillTreeStat.HeavyDamage => Math.Min(SkillTreeFormulas.HeavyDamageCapPercent, rank * SkillTreeFormulas.HeavyDamagePercentPerRank),
            SkillTreeStat.MaxTP => rank * SkillTreeFormulas.MaxTpPercentPerRank,
            SkillTreeStat.SpellAttack => Math.Min(SkillTreeFormulas.SpellAttackCapPercent, rank * SkillTreeFormulas.SpellAttackPercentPerRank),
            SkillTreeStat.PetDamage => rank * SkillTreeFormulas.PetDamagePerRank,
            SkillTreeStat.PetHeal => rank * SkillTreeFormulas.PetHealPerRank,
            SkillTreeStat.InstanceKill => Math.Min(SkillTreeFormulas.InstanceKillCapPercent, rank * SkillTreeFormulas.InstanceKillPercentPerRank),
            SkillTreeStat.SpellPower => rank * SkillTreeFormulas.SpellPowerPercentPerRank,
            SkillTreeStat.SpellHeal => rank * SkillTreeFormulas.SpellHealPerRank,
            _ => 0
        };
    }
}
