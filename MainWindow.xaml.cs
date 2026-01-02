using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SandSimulator
{
    public partial class MainWindow : Window
    {
        private const int GridWidth = 1600;
        private const int GridHeight = 1024;
        private const int GridPixelCount = GridWidth * GridHeight;

        private WriteableBitmap _writeableBitmap;
        private Stopwatch _timer;
        private int _frameCount = 0;
        private double _lastFrameTime = 0;

        private bool _isDrawing = false;

        private int _mouseX = 0;
        private int _mouseY = 0;
        private int _brushSize = 30;
        private uint _mouseColor = 0xFFFFFF00;

        private readonly Queue<double> _frameHistory = new Queue<double>();
        private const int MaxGraphPoints = 200;
        private const double GraphScale = 10.0;
        private double _maxRecordedTime = 0;

        private readonly RandomEx _rand = new RandomEx();

        public MainWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            _writeableBitmap = new WriteableBitmap(
                GridWidth,
                GridHeight,
                96,
                96,
                PixelFormats.Pbgra32,
                null);

            DisplayImage.Source = _writeableBitmap;

            CompositionTarget.Rendering += OnRendering;

            DisplayImage.MouseLeftButtonUp += DisplayImage_MouseLeftButtonUp;
            DisplayImage.MouseMove += DisplayImage_MouseMove;
            DisplayImage.MouseLeave += DisplayImage_MouseLeave;

            _timer = Stopwatch.StartNew();
        }

        private void OnRendering(object sender, EventArgs e)
        {
            long start = Stopwatch.GetTimestamp();

            UpdatePixels();

            long end = Stopwatch.GetTimestamp();

            double currentFrameMs = (double)(end - start) * 1000.0 / Stopwatch.Frequency;

            UpdateGraph(currentFrameMs);
            UpdateStats(currentFrameMs);
        }

        private void UpdatePixels()
        {
            if (_isDrawing)
            {
                DrawPixelBlock(_mouseX, _mouseY, _brushSize, _mouseColor);
            }

            SandSimulation();
        }

        private unsafe void SandSimulation()
        {
            _writeableBitmap.Lock();
            uint* pBackBuffer = (uint*)_writeableBitmap.BackBuffer;

            // Start from GridHeight - 2. 
            // The bottom-most row (GridHeight-1) cannot fall, so we skip it.
            for (int y = GridHeight - 2; y >= 0; y--)
            {
                int rowOffset = y * GridWidth;
                int belowRowOffset = rowOffset + GridWidth;
                int maxX = GridWidth - 1;

                // Alternate loop direction based on frame count
                if (_frameCount % 2 == 0)
                {
                    // --- Left to Right Scan ---
                    for (int x = 0; x < GridWidth; x++)
                    {
                        int i = rowOffset + x;
                        uint color = pBackBuffer[i];

                        if (color == 0) continue;

                        int belowIndex = belowRowOffset + x;
                        int belowRightIndex = belowIndex + 1;
                        int belowLeftIndex = belowIndex - 1;

                        if (pBackBuffer[belowIndex] == 0)
                        {
                            pBackBuffer[belowIndex] = color;
                            pBackBuffer[i] = 0;
                            continue;
                        }

                        bool leftAvailable = x > 0 && pBackBuffer[belowLeftIndex] == 0;
                        bool rightAvailable = x < maxX && pBackBuffer[belowRightIndex] == 0;

                        if (leftAvailable && rightAvailable)
                        {
                            if (_rand.NextBoolean())
                            {
                                pBackBuffer[belowRightIndex] = color;
                                pBackBuffer[i] = 0;
                            }
                            else
                            {
                                pBackBuffer[belowLeftIndex] = color;
                                pBackBuffer[i] = 0;
                            }
                        }
                        else if (rightAvailable)
                        {
                            pBackBuffer[belowRightIndex] = color;
                            pBackBuffer[i] = 0;
                        }
                        else if (leftAvailable)
                        {
                            pBackBuffer[belowLeftIndex] = color;
                            pBackBuffer[i] = 0;
                        }
                    }
                }
                else
                {
                    // --- Right to Left Scan ---
                    for (int x = maxX; x >= 0; x--)
                    {
                        int i = rowOffset + x;
                        uint color = pBackBuffer[i];

                        if (color == 0) continue;

                        int belowIndex = belowRowOffset + x;
                        int belowRightIndex = belowIndex + 1;
                        int belowLeftIndex = belowIndex - 1;

                        if (pBackBuffer[belowIndex] == 0)
                        {
                            pBackBuffer[belowIndex] = color;
                            pBackBuffer[i] = 0;
                            continue;
                        }

                        bool leftAvailable = x > 0 && pBackBuffer[belowLeftIndex] == 0;
                        bool rightAvailable = x < maxX && pBackBuffer[belowRightIndex] == 0;

                        if (leftAvailable && rightAvailable)
                        {
                            if (_rand.NextBoolean())
                            {
                                pBackBuffer[belowLeftIndex] = color;
                                pBackBuffer[i] = 0;
                            }
                            else
                            {
                                pBackBuffer[belowRightIndex] = color;
                                pBackBuffer[i] = 0;
                            }
                        }
                        else if (leftAvailable)
                        {
                            pBackBuffer[belowLeftIndex] = color;
                            pBackBuffer[i] = 0;
                        }
                        else if (rightAvailable)
                        {
                            pBackBuffer[belowRightIndex] = color;
                            pBackBuffer[i] = 0;
                        }
                    }
                }
            }

            _writeableBitmap.AddDirtyRect(new Int32Rect(0, 0, GridWidth, GridHeight));
            _writeableBitmap.Unlock();
        }

        private unsafe void DrawPixelBlock(int cx, int cy, int size, uint color)
        {
            _writeableBitmap.Lock();

            uint* pBackBuffer = (uint*)_writeableBitmap.BackBuffer;

            for (int y = cy - size; y < cy + size; y++)
            {
                for (int x = cx - size; x < cx + size; x++)
                {
                    if (x >= 0 && x < GridWidth && y >= 0 && y < GridHeight)
                    {
                        pBackBuffer[y * GridWidth + x] = color;
                    }
                }
            }

            _writeableBitmap.AddDirtyRect(new Int32Rect(0, 0, GridWidth, GridHeight));
            _writeableBitmap.Unlock();
        }

        private void DisplayImage_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            MapToBitmapCoordinates(e.GetPosition(DisplayImage), out int x, out int y);

            _mouseX = x;
            _mouseY = y;
            _isDrawing = true;

            DisplayImage.CaptureMouse();
        }

        private void DisplayImage_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            _isDrawing = false;
            if (DisplayImage.IsMouseCaptured)
                DisplayImage.ReleaseMouseCapture();
        }

        private void DisplayImage_MouseMove(object sender, MouseEventArgs e)
        {
            MapToBitmapCoordinates(e.GetPosition(DisplayImage), out int x, out int y);

            _mouseX = x;
            _mouseY = y;
        }

        private void DisplayImage_MouseLeave(object sender, MouseEventArgs e)
        {
            _isDrawing = false;
            if (DisplayImage.IsMouseCaptured)
                DisplayImage.ReleaseMouseCapture();
        }

        private void MapToBitmapCoordinates(Point mousePos, out int x, out int y)
        {
            double xScale = _writeableBitmap.PixelWidth / DisplayImage.ActualWidth;
            double yScale = _writeableBitmap.PixelHeight / DisplayImage.ActualHeight;

            x = (int)(mousePos.X * xScale);
            y = (int)(mousePos.Y * yScale);
        }

        private void UpdateGraph(double currentMs)
        {
            _frameHistory.Enqueue(currentMs);
            if (_frameHistory.Count > MaxGraphPoints)
            {
                _frameHistory.Dequeue();
            }

            if (currentMs > _maxRecordedTime) _maxRecordedTime = currentMs;
            else _maxRecordedTime *= 0.99;

            var points = new PointCollection();
            int x = 0;
            int stepX = (int)(ActualWidth / MaxGraphPoints);
            if (stepX < 1) stepX = 1;

            double baseHeight = ActualHeight;

            foreach (var ms in _frameHistory)
            {
                double height = ms * GraphScale;
                double y = baseHeight - height;

                points.Add(new Point(x, y));
                x += stepX;
            }

            PerfGraph.Points = points;

            if (currentMs > 16.6)
                PerfGraph.Stroke = Brushes.Red;
            else
                PerfGraph.Stroke = Brushes.LimeGreen;
        }

        private void UpdateStats(double currentMs = 0)
        {
            _frameCount++;
            double elapsed = _timer.Elapsed.TotalSeconds;

            if (elapsed - _lastFrameTime >= 1.0)
            {
                double fps = _frameCount / (elapsed - _lastFrameTime);
                long memory = GC.GetTotalMemory(false) / 1024 / 1024;

                StatsText.Text = $"Grid: {GridWidth}x{GridHeight}\n" +
                                 $"FPS: {fps:F1}\n" +
                                 $"Sim Time: {currentMs:F2} ms (Max: {_maxRecordedTime:F1} ms)\n" +
                                 $"Memory: {memory} MB";

                _frameCount = 0;
                _lastFrameTime = elapsed;
            }
        }
    }
}
