using System;
using System.Drawing;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace ArdisCVDCore.trends
{
    public abstract class TrendForm : Form, ITrendChartHost
    {
        protected int numberOfPointsInChart = 3600;
        protected int numberOfPointsInArea = 100;

        private const int AllPointsIndex = 10;

        public double MaximumYAxis { get; set; }
        public double MinimumYAxis { get; set; }
        public int PointsViewIndex { get; set; }

        private readonly Timer _timer;
        private readonly HScrollBar _scrollBar;

        private int _leftLimit;
        private bool _valChangingOn;
        private int _tickCount;

        protected Chart chart;

        protected TrendForm(string title, double yMinimum, double yMaximum)
        {
            MinimumYAxis = yMinimum;
            MaximumYAxis = yMaximum;

            Text = title;
            Icon = Res.AppIcon;
            TopLevel = false;
            FormBorderStyle = FormBorderStyle.None;
            Dock = DockStyle.Fill;

            ChartArea area = new ChartArea("ChartArea1");
            area.AxisX.IsLabelAutoFit = false;
            area.AxisX.LabelStyle.Angle = -90;
            area.AxisX.MajorGrid.LineColor = Color.Silver;
            area.AxisY.MajorGrid.LineColor = Color.Silver;
            area.AxisY.Minimum = yMinimum;
            area.AxisY.Maximum = yMaximum;

            Legend legend = new Legend("Legend1");
            legend.BackColor = Color.Transparent;
            legend.DockedToChartArea = "ChartArea1";
            legend.Docking = Docking.Left;

            chart = new Chart { Dock = DockStyle.Fill };
            chart.ChartAreas.Add(area);
            chart.Legends.Add(legend);
            chart.MouseClick += Chart_MouseClick;
            chart.MouseWheel += Chart_MouseWheel;

            _scrollBar = new HScrollBar
            {
                Dock = DockStyle.Bottom,
                MaximumSize = new Size(0, 16),
                Maximum = 1009,
                Visible = false,
                Enabled = false
            };
            _scrollBar.ValueChanged += ScrollBar_ValueChanged;
            _scrollBar.MouseEnter += delegate { _valChangingOn = true; };
            _scrollBar.MouseLeave += delegate { _valChangingOn = false; };

            Controls.Add(chart);
            Controls.Add(_scrollBar);

            _timer = new Timer { Interval = 1000 };
            _timer.Tick += Timer_Tick;
        }

        protected Series AddSeries(string name, string legendText, Color color, int borderWidth)
        {
            Series series = new Series(name)
            {
                ChartArea = "ChartArea1",
                ChartType = SeriesChartType.Line,
                Legend = "Legend1",
                LegendText = legendText,
                Color = color,
                BorderWidth = borderWidth
            };
            chart.Series.Add(series);
            return series;
        }

        protected Series AddSetPointSeries(string name, string legendText, Color color)
        {
            Series series = AddSeries(name, legendText, color, 1);
            series.BorderDashStyle = ChartDashStyle.Dash;
            return series;
        }

        public void StartRecording(bool clear)
        {
            if (clear)
                ClearHistory();
            _timer.Start();
        }

        public void StopRecording()
        {
            _timer.Stop();
        }

        private void ClearHistory()
        {
            foreach (Series series in chart.Series)
                series.Points.Clear();

            _tickCount = 0;
            _leftLimit = 0;
            _scrollBar.Enabled = false;
            _scrollBar.Visible = false;
            chart.ChartAreas["ChartArea1"].AxisX.Minimum = double.NaN;
            chart.ChartAreas["ChartArea1"].AxisX.Maximum = double.NaN;
        }

        protected abstract void AppendPoints(string xTime);

        protected void Plot(string seriesName, string xTime, double y, bool gap)
        {
            int index = chart.Series[seriesName].Points.AddXY(xTime, y);
            if (gap)
                chart.Series[seriesName].Points[index].IsEmpty = true;
        }

        protected void Plot(string seriesName, string xTime, double y)
        {
            chart.Series[seriesName].Points.AddXY(xTime, y);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            chart.ChartAreas["ChartArea1"].AxisX.ScaleView.Zoomable = true;
            chart.ChartAreas["ChartArea1"].AxisY.ScaleView.Zoomable = true;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _timer.Stop();
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _timer.Dispose();
            base.Dispose(disposing);
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            _tickCount++;
            int count = _tickCount;
            string xTime = DateTime.Now.ToLongTimeString();

            TrimPoints();

            if (count > numberOfPointsInChart)
                _leftLimit = count - numberOfPointsInChart;

            AppendPoints(xTime);
            UpdateXView();
        }

        private void UpdateXView()
        {
            int count = _tickCount;
            if (count > numberOfPointsInArea)
            {
                _scrollBar.Enabled = true;
                _scrollBar.Visible = true;
                if (!_valChangingOn)
                {
                    _scrollBar.Maximum = count;
                    _scrollBar.Minimum = _leftLimit;
                    _scrollBar.LargeChange = numberOfPointsInArea / count + numberOfPointsInArea;
                    _scrollBar.Value = _scrollBar.Maximum - numberOfPointsInArea;
                    ShowScrolledRange();
                }
            }
            else if (!_valChangingOn)
            {
                _scrollBar.Enabled = false;
                _scrollBar.Visible = false;
                Area.AxisX.Maximum = count;
                Area.AxisX.Minimum = count - numberOfPointsInArea;
            }
        }

        private void ApplyPointsView()
        {
            PointsViewIndex = Math.Max(0, Math.Min(AllPointsIndex, PointsViewIndex));
            numberOfPointsInArea = PointsViewIndex == AllPointsIndex
                ? numberOfPointsInChart
                : (PointsViewIndex + 1) * 100;
            UpdateXView();
        }

        private void TrimPoints()
        {
            if (chart.Series.Count == 0 || chart.Series[0].Points.Count < numberOfPointsInChart)
                return;

            foreach (Series series in chart.Series)
                series.Points.RemoveAt(0);
        }

        private void ScrollBar_ValueChanged(object sender, EventArgs e)
        {
            ShowScrolledRange();
        }

        private void ShowScrolledRange()
        {
            double first = _scrollBar.Value - _leftLimit;
            chart.ChartAreas["ChartArea1"].AxisX.Minimum = first;
            chart.ChartAreas["ChartArea1"].AxisX.Maximum = first + numberOfPointsInArea;
        }

        private void Chart_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Right)
                return;

            MinimumYAxis = chart.ChartAreas["ChartArea1"].AxisY.Minimum;
            MaximumYAxis = chart.ChartAreas["ChartArea1"].AxisY.Maximum;

            GraphScaler graphScaler = new GraphScaler(this);
            graphScaler.StartPosition = FormStartPosition.Manual;
            graphScaler.Location = CenterOverChart(graphScaler.Size);
            if (graphScaler.ShowDialog() != DialogResult.OK)
                return;

            chart.ChartAreas["ChartArea1"].AxisY.Minimum = MinimumYAxis;
            chart.ChartAreas["ChartArea1"].AxisY.Maximum = MaximumYAxis;

            if (_tickCount > numberOfPointsInChart)
                _leftLimit = _tickCount - numberOfPointsInChart;

            ApplyPointsView();
        }

        private Point CenterOverChart(Size size)
        {
            Rectangle over = chart.RectangleToScreen(chart.ClientRectangle);
            Rectangle screen = Screen.FromRectangle(over).WorkingArea;

            int x = over.Left + (over.Width - size.Width) / 2;
            int y = over.Top + (over.Height - size.Height) / 2;
            x = Math.Max(screen.Left, Math.Min(screen.Right - size.Width, x));
            y = Math.Max(screen.Top, Math.Min(screen.Bottom - size.Height, y));
            return new Point(x, y);
        }

        private void Chart_MouseWheel(object sender, MouseEventArgs e)
        {
            if (e.Delta == 0)
                return;

            RectangleF plot = PlotRectangle();
            if (plot.Width <= 0 || plot.Height <= 0)
                return;

            if (e.Y > plot.Bottom)
            {
                PointsViewIndex += e.Delta > 0 ? 1 : -1;
                ApplyPointsView();
            }
            else if (e.X < plot.Left)
            {
                OnChartMouseWheel(e);
            }
        }

        private RectangleF PlotRectangle()
        {
            RectangleF area = Area.Position.ToRectangleF();
            RectangleF inner = Area.InnerPlotPosition.ToRectangleF();
            float w = chart.ClientSize.Width / 100f;
            float h = chart.ClientSize.Height / 100f;
            RectangleF areaPx = new RectangleF(area.X * w, area.Y * h, area.Width * w, area.Height * h);
            float iw = areaPx.Width / 100f;
            float ih = areaPx.Height / 100f;
            return new RectangleF(areaPx.X + inner.X * iw, areaPx.Y + inner.Y * ih, inner.Width * iw, inner.Height * ih);
        }

        protected virtual void OnChartMouseWheel(MouseEventArgs e)
        {
            double max = chart.ChartAreas["ChartArea1"].AxisY.Maximum;
            double min = chart.ChartAreas["ChartArea1"].AxisY.Minimum;

            if (e.Delta > 0)
            {
                if (max >= 10) max += 10;
                else if (max >= 1 & max < 10) max += 1;
                else if (max >= 0.1 & max < 1) max += 0.1;
                else if (max >= 0.01 & max < 0.1) max += 0.01;
                else if (max >= 0.001 & max < 0.01) max += 0.001;
            }
            else if (e.Delta < 0)
            {
                if (max > 10 + min) max -= 10;
                else if (max > 1 & max <= 10) max -= 1;
                else if (max > 0.1 & max <= 1) max -= 0.1;
                else if (max > 0.01 & max <= 0.1) max -= 0.01;
                else if (max > 0.001 & max <= 0.01) max -= 0.001;
            }

            if (max > 10 + min)
            {
                max = Math.Round(max);
                min = Math.Round(min);
            }
            else if (max >= 1 & max < 10)
            {
                max = Math.Round(max, 1);
                min = Math.Round(min, 1);
            }
            else if (max >= 0.1 & max < 1)
            {
                max = Math.Round(max, 2);
                min = Math.Round(min, 2);
            }
            else
            {
                max = Math.Round(max, 3);
                min = Math.Round(min, 3);
            }

            if (max <= min) max += (min - max) * 2 + 0.001;

            chart.ChartAreas["ChartArea1"].AxisY.Maximum = max;
            chart.ChartAreas["ChartArea1"].AxisY.Minimum = min;
        }

        protected ChartArea Area
        {
            get { return chart.ChartAreas["ChartArea1"]; }
        }
    }
}
