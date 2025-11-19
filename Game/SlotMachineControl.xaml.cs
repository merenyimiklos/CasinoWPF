using CasinoTeacher.Engine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace CasinoTeacher.Game
{
    /// <summary>
    /// Interaction logic for SlotMachineControl.xaml
    /// </summary>
    public partial class SlotMachineControl : UserControl
    {
        private const int VisibleRows = 3;
        private const int SymbolWidth = 200;
        private const int SymbolHeight = 60;

        private readonly SlotReel _reelA;
        private readonly SlotReel _reelB;
        private readonly SlotReel _reelC;
        private readonly PayoutTable _payout;
        private readonly Rng _rng;

        private Func<int> _getBet;
        private Action<int> _onWin;
        private Func<int, bool> _canSpend;

        public SlotMachineControl()
        {
            InitializeComponent();

            _rng = new Rng();
            _payout = new PayoutTable();

            _reelA = new SlotReel(Reel1, SymbolWidth, SymbolHeight, VisibleRows, CreateSymbolVisual);
            _reelB = new SlotReel(Reel2, SymbolWidth, SymbolHeight, VisibleRows, CreateSymbolVisual);
            _reelC = new SlotReel(Reel3, SymbolWidth, SymbolHeight, VisibleRows, CreateSymbolVisual);

            // Kezdő kitöltés
            _reelA.FillInitial(_rng);
            _reelB.FillInitial(_rng);
            _reelC.FillInitial(_rng);

            // Kar “feedback”
            HandleBall.MouseLeftButtonDown += (s, e) =>
            {
                RaiseHandle();
                Spin();
            };
        }

        public void SetGetBetFunc(Func<int> getter)
        {
            _getBet = getter;
        }

        public void SetOnWin(Action<int> onWin)
        {
            _onWin = onWin;
        }

        public void SetCanSpend(Func<int, bool> canSpend)
        {
            _canSpend = canSpend;
        }

        public void Spin()
        {
            if (_getBet == null || _canSpend == null || _onWin == null) return;

            var bet = _getBet();
            var ok = _canSpend(bet);
            if (!ok) return;

            // Véletlen cél szimbólumok a 3 középső cellára
            var resultA = _payout.PickWeighted(_rng);
            var resultB = _payout.PickWeighted(_rng);
            var resultC = _payout.PickWeighted(_rng);

            // Henger animációk különböző idővel, hogy “életszerű” legyen
            _reelA.SpinFor(TimeSpan.FromMilliseconds(1200), _rng, resultA);
            _reelB.SpinFor(TimeSpan.FromMilliseconds(1500), _rng, resultB);
            _reelC.SpinFor(TimeSpan.FromMilliseconds(1800), _rng, resultC, onCompleted: () =>
            {
                var line = new[] { resultA, resultB, resultC };
                var win = _payout.CalculateWin(bet, line);
                _onWin(win);
                if (win > 0)
                {
                    FlashWin(line);
                }
            });

            LowerHandle();
        }

        private void FlashWin(Symbol[] line)
        {
            // Egyszerű vizuális visszajelzés: keret villanás
            var borderList = new[] { Reel1.Parent as FrameworkElement, Reel2.Parent as FrameworkElement, Reel3.Parent as FrameworkElement }
                             .OfType<Border>()
                             .ToList();

            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(90) };
            int ticks = 0;
            timer.Tick += (s, e) =>
            {
                ticks++;
                foreach (var b in borderList)
                {
                    var bg = ticks % 2 == 0 ? (Brush)new SolidColorBrush(Color.FromRgb(15, 23, 42))
                                            : (Brush)new SolidColorBrush(Color.FromRgb(16, 185, 129));
                    b.Background = bg;
                }
                if (ticks >= 8)
                {
                    foreach (var b in borderList)
                    {
                        b.Background = new SolidColorBrush(Color.FromRgb(15, 23, 42));
                    }
                    timer.Stop();
                }
            };
            timer.Start();
        }

        private void RaiseHandle()
        {
            HandleBall.RenderTransform = new TranslateTransform(0, -8);
        }

        private void LowerHandle()
        {
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            t.Tick += (s, e) =>
            {
                HandleBall.RenderTransform = null;
                t.Stop();
            };
            t.Start();
        }

        // Szimbólum kirajzolása. Nincs kép fájl, vektoros alakzatok.
        private FrameworkElement CreateSymbolVisual(Symbol symbol)
        {
            var info = SymbolInfo.Get(symbol);

            var root = new Grid
            {
                Width = SymbolWidth,
                Height = SymbolHeight,
                Background = new SolidColorBrush(info.Background)
            };

            root.Effect = new System.Windows.Media.Effects.DropShadowEffect
            {
                ShadowDepth = 0,
                BlurRadius = 8,
                Color = Color.FromRgb(20, 20, 20),
                Opacity = .6
            };

            var rect = new Rectangle
            {
                RadiusX = 10,
                RadiusY = 10,
                Fill = new LinearGradientBrush(info.Background, Color.Multiply(info.Background, 0.85f), 90)
            };
            root.Children.Add(rect);

            var text = new TextBlock
            {
                Text = info.Label,
                Foreground = new SolidColorBrush(info.Foreground),
                FontWeight = FontWeights.Bold,
                FontSize = 20,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            root.Children.Add(text);

            return root;
        }
    }
}