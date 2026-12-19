using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using DECK.Constants;
using DECK.Models;

namespace DECK.Views.Controls
{
    public partial class PixelFaceControl : UserControl
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct NativePoint
        {
            public int X;
            public int Y;
        }

        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out NativePoint lpPoint);

        private readonly DispatcherTimer _lookTimer = new();
        private readonly DispatcherTimer _blinkTimer = new();


        private const double MaxLookingDistancePx = 300.0;
        private const double MinLookingDistancePx = 1.0;
        private const double BlinkClosedScaleY = 0.1;

        private double _currentOffsetX;
        private double _currentOffsetY;
        private bool _isBlinking = false;

        public PixelExpression CurrentExpression { get; private set; } = PixelExpression.Idle;

        public PixelFaceControl()
        {
            InitializeComponent();

            _lookTimer.Interval = TimeSpan.FromMilliseconds(AppConstants.PixelFace.LookTrackingIntervalMs);
            _lookTimer.Tick += OnLookTick;
            _lookTimer.Start();

            _blinkTimer.Interval = TimeSpan.FromMilliseconds(AppConstants.PixelFace.BlinkIntervalMs);
            _blinkTimer.Tick += OnBlinkTick;
            _blinkTimer.Start();
        }

        public void SetExpression(PixelExpression expression)
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.Invoke(() => SetExpression(expression));
                return;
            }

            CurrentExpression = expression;

            (string key, double scaleY, double leftAngle, double opacity) = expression switch
            {
                PixelExpression.Warning => (AppConstants.Themes.StatusWarningBrushKey, 1.0, AppConstants.PixelFace.FrownAngleDeg, 1.0),
                PixelExpression.Error => (AppConstants.Themes.StatusErrorBrushKey, 1.0, AppConstants.PixelFace.FrownAngleDeg, 1.0),
                PixelExpression.Sleep => (AppConstants.Themes.AccentPrimaryBrushKey, AppConstants.PixelFace.SleepScaleY, 0.0, AppConstants.PixelFace.SleepOpacity),
                _ => (AppConstants.Themes.AccentPrimaryBrushKey, 1.0, 0.0, 1.0)
            };

            if (TryFindResource(key) is Brush accentBrush)
            {
                LeftEye.Fill = accentBrush;
                RightEye.Fill = accentBrush;
            }

            LeftEyeRotate.Angle = leftAngle;
            RightEyeRotate.Angle = -leftAngle;

            if (!_isBlinking)
            {
                LeftEyeScale.ScaleY = scaleY;
                RightEyeScale.ScaleY = scaleY;
            }

            FaceCanvas.Opacity = opacity;
        }

        private void OnLookTick(object? sender, EventArgs e)
        {
            if (!IsVisible
                || CurrentExpression == PixelExpression.Sleep
                || PresentationSource.FromVisual(FaceCanvas) is null
                || !GetCursorPos(out var cursor))
                return;

            Point centerScreen;
            try
            {
                double halfCanvas = AppConstants.PixelFace.CanvasSizePx / 2.0;
                centerScreen = PointToScreen(new Point(halfCanvas, halfCanvas));
            }
            catch (InvalidOperationException)
            {
                return;
            }

            double dx = cursor.X - centerScreen.X;
            double dy = cursor.Y - centerScreen.Y;
            double distance = Math.Sqrt(dx * dx + dy * dy);

            double targetX = 0.0;
            double targetY = 0.0;
            if (distance > MinLookingDistancePx)
            {
                double strength = Math.Min(1.0, distance / MaxLookingDistancePx);
                double scale = strength * AppConstants.PixelFace.MaxLookOffsetPx / distance;
                targetX = dx * scale;
                targetY = dy * scale;
            }

            _currentOffsetX += (targetX - _currentOffsetX) * AppConstants.PixelFace.LookInertiaFactor;
            _currentOffsetY += (targetY - _currentOffsetY) * AppConstants.PixelFace.LookInertiaFactor;

            double top = AppConstants.PixelFace.EyeBaseY + _currentOffsetY;
            Canvas.SetLeft(LeftEye, AppConstants.PixelFace.LeftEyeBaseX + _currentOffsetX);
            Canvas.SetTop(LeftEye, top);
            Canvas.SetLeft(RightEye, AppConstants.PixelFace.RightEyeBaseX + _currentOffsetX);
            Canvas.SetTop(RightEye, top);
        }

        private async void OnBlinkTick(object? sender, EventArgs e)
        {
            if (!IsVisible || _isBlinking || CurrentExpression == PixelExpression.Sleep) return;

            _isBlinking = true;
            LeftEyeScale.ScaleY = BlinkClosedScaleY;
            RightEyeScale.ScaleY = BlinkClosedScaleY;

            await Task.Delay(AppConstants.PixelFace.BlinkCloseDurationMs);
            _isBlinking = false;

            SetExpression(CurrentExpression);
        }

        private void OnControlUnloaded(object sender, RoutedEventArgs e)
        {
            _lookTimer.Stop();
            _blinkTimer.Stop();
            _lookTimer.Tick -= OnLookTick;
            _blinkTimer.Tick -= OnBlinkTick;
        }
    }
}