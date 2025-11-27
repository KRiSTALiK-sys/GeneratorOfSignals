using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using Microsoft.Win32;
using OxyPlot;
using OxyPlot.Series;
using OxyPlot.Axes;
using System.Data.SQLite;
using System.Data;

namespace JuniorТестовоеЗадание
{
    /// <summary>
    /// Логика взаимодействия для MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private string databasePath = "signals.db";
        private SQLiteConnection connection;
        public MainWindow()
        {
            InitializeComponent();
            InitializeDatabase();

            cmbSignalType.Items.Add("Синус");
            cmbSignalType.Items.Add("Меандр");
            cmbSignalType.Items.Add("Треугольный");
            cmbSignalType.Items.Add("Пилообразный");
            cmbSignalType.SelectedIndex = 0;

            txtAmplitude.Text = "1";
            txtFrequency.Text = "1";
            txtPoints.Text = "1000";
            txtPeriods.Text = "2";
        }

        private void InitializeDatabase()
        {
            try
            {
                connection = new SQLiteConnection($"Data Source={databasePath};Version=3;");
                connection.Open();

                string createTableQuery = @"
                CREATE TABLE IF NOT EXISTS Signals (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    SignalType TEXT NOT NULL,
                    Amplitude REAL NOT NULL,
                    Frequency REAL NOT NULL,
                    PointsCount INTEGER NOT NULL,
                    PeriodsCount INTEGER NOT NULL,
                    MaxValue REAL NOT NULL,
                    MinValue REAL NOT NULL,
                    AvgValue REAL NOT NULL,
                    ZeroCrossings INTEGER NOT NULL,
                    CreatedDate DATETIME DEFAULT CURRENT_TIMESTAMP
                )";

                using (var command = new SQLiteCommand(createTableQuery, connection))
                {
                    command.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка инициализации базы данных: {ex.Message}\n\nИспользуется режим без БД.", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private List<DataPoint> signalPoints = new List<DataPoint>();

        public class DataPoint
        {
            public double Time { get; set; }
            public double Value { get; set; }
        }

        private void GenerateSignal()
        {
            try
            {
                double amplitude = double.Parse(txtAmplitude.Text);
                double frequency = double.Parse(txtFrequency.Text);
                int pointsCount = int.Parse(txtPoints.Text);
                int periods = int.Parse(txtPeriods.Text);
                string signalType = cmbSignalType.SelectedItem.ToString();

                if (amplitude <= 0) throw new Exception("Амплитуда должна быть больше 0");
                if (frequency <= 0) throw new Exception("Частота должна быть больше 0");
                if (pointsCount < 100 || pointsCount > 10000)
                    throw new Exception("Количество точек должно быть от 100 до 10000");
                if (periods <= 0) throw new Exception("Количество периодов должно быть больше 0");

                signalPoints.Clear();

                double totalTime = periods / frequency;

                for (int i = 0; i < pointsCount; i++)
                {
                    double time = i * totalTime / pointsCount;
                    double value = 0;

                    switch (signalType)
                    {
                        case "Синус":
                            value = GenerateSineWave(time, amplitude, frequency);
                            break;
                        case "Меандр":
                            value = GenerateSquareWave(time, amplitude, frequency);
                            break;
                        case "Треугольный":
                            value = GenerateTriangleWave(time, amplitude, frequency);
                            break;
                        case "Пилообразный":
                            value = GenerateSawtoothWave(time, amplitude, frequency);
                            break;
                    }

                    signalPoints.Add(new DataPoint { Time = time, Value = value });
                }

                ProcessSignal();
                DrawChartWithOxyPlot();

                txtStatus.Text = $"Сигнал успешно сгенерирован! Тип: {signalType}, Амплитуда: {amplitude}, Частота: {frequency} Гц";
            }
            catch (FormatException)
            {
                MessageBox.Show("Ошибка в формате чисел! Проверьте правильность введенных значений.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private double GenerateSineWave(double time, double amplitude, double frequency)
        {
            return amplitude * Math.Sin(2 * Math.PI * frequency * time);
        }

        private double GenerateSquareWave(double time, double amplitude, double frequency)
        {
            double phase = 2 * Math.PI * frequency * time;
            return Math.Sin(phase) >= 0 ? amplitude : -amplitude;
        }

        private double GenerateTriangleWave(double time, double amplitude, double frequency)
        {
            double period = 1.0 / frequency;
            double phase = (time % period) / period;

            if (phase < 0.25)
                return 4 * amplitude * phase;
            else if (phase < 0.75)
                return 2 * amplitude * (1 - 2 * phase);
            else
                return 4 * amplitude * (phase - 1);
        }

        private double GenerateSawtoothWave(double time, double amplitude, double frequency)
        {
            double period = 1.0 / frequency;
            double phase = (time % period) / period;

            return 2 * amplitude * (phase - 0.5);
        }

        private void ProcessSignal()
        {
            if (signalPoints.Count == 0) return;

            double maxValue = signalPoints.Max(p => p.Value);
            txtMaxValue.Text = maxValue.ToString("F4");

            double minValue = signalPoints.Min(p => p.Value);
            txtMinValue.Text = minValue.ToString("F4");

            double avgValue = signalPoints.Average(p => p.Value);
            txtAvgValue.Text = avgValue.ToString("F4");

            int zeroCrossings = 0;
            for (int i = 1; i < signalPoints.Count; i++)
            {
                if (signalPoints[i - 1].Value * signalPoints[i].Value < 0)
                {
                    zeroCrossings++;
                }
            }
            txtZeroCrossings.Text = zeroCrossings.ToString();
        }

        private void DrawChartWithOxyPlot()
        {
            if (signalPoints.Count == 0) return;

            var model = new PlotModel
            {
                Title = $"{cmbSignalType.SelectedItem} сигнал (Амплитуда: {txtAmplitude.Text}, Частота: {txtFrequency.Text} Гц)"
            };

            model.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Bottom,
                Title = "Время (с)",
                MajorGridlineStyle = LineStyle.Solid,
                MajorGridlineColor = OxyColor.FromArgb(40, 0, 0, 0),
                MinorGridlineStyle = LineStyle.Dot,
                MinorGridlineColor = OxyColor.FromArgb(20, 0, 0, 0)
            });

            model.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Left,
                Title = "Амплитуда",
                MajorGridlineStyle = LineStyle.Solid,
                MajorGridlineColor = OxyColor.FromArgb(40, 0, 0, 0),
                MinorGridlineStyle = LineStyle.Dot,
                MinorGridlineColor = OxyColor.FromArgb(20, 0, 0, 0)
            });

            var signalSeries = new LineSeries
            {
                Title = "Сигнал",
                Color = OxyColors.Blue,
                StrokeThickness = 2,
                MarkerType = MarkerType.None
            };

            int step = Math.Max(1, signalPoints.Count / 1000);
            for (int i = 0; i < signalPoints.Count; i += step)
            {
                signalSeries.Points.Add(new OxyPlot.DataPoint(signalPoints[i].Time, signalPoints[i].Value));
            }

            model.Series.Add(signalSeries);

            var zeroLine = new LineSeries
            {
                Title = "Нулевая линия",
                Color = OxyColors.Red,
                StrokeThickness = 1,
                LineStyle = LineStyle.Dash,
                MarkerType = MarkerType.None
            };

            double maxTime = signalPoints.Max(p => p.Time);
            zeroLine.Points.Add(new OxyPlot.DataPoint(0, 0));
            zeroLine.Points.Add(new OxyPlot.DataPoint(maxTime, 0));

            model.Series.Add(zeroLine);

            plotView.Model = model;
        }

        private void SaveToExcel()
        {
            if (signalPoints.Count == 0)
            {
                MessageBox.Show("Сначала сгенерируйте сигнал!", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                SaveFileDialog saveDialog = new SaveFileDialog();
                saveDialog.Filter = "CSV files (*.csv)|*.csv|Text files (*.txt)|*.txt";

                double amplitude = double.Parse(txtAmplitude.Text);
                double frequency = double.Parse(txtFrequency.Text);
                string signalType = GetSignalTypeShortName(cmbSignalType.SelectedItem.ToString());
                string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                saveDialog.FileName = $"{signalType}_A{amplitude}_F{frequency}_{timestamp}.csv";

                if (saveDialog.ShowDialog() == true)
                {
                    using (StreamWriter writer = new StreamWriter(saveDialog.FileName, false, System.Text.Encoding.UTF8))
                    {
                        writer.WriteLine("Параметры генерации сигнала");
                        writer.WriteLine($"Тип сигнала: {cmbSignalType.SelectedItem}");
                        writer.WriteLine($"Амплитуда: {amplitude}");
                        writer.WriteLine($"Частота: {frequency} Гц");
                        writer.WriteLine($"Количество точек: {signalPoints.Count}");
                        writer.WriteLine($"Количество периодов: {txtPeriods.Text}");
                        writer.WriteLine($"Максимальное значение: {txtMaxValue.Text}");
                        writer.WriteLine($"Минимальное значение: {txtMinValue.Text}");
                        writer.WriteLine($"Среднее значение: {txtAvgValue.Text}");
                        writer.WriteLine($"Пересечения нуля: {txtZeroCrossings.Text}");
                        writer.WriteLine(" ");

                        writer.WriteLine("Время, значение");

                        foreach (var point in signalPoints)
                        {
                            writer.WriteLine($"{point.Time:F6},{point.Value:F6}");
                        }
                    }

                    txtStatus.Text = $"Файл успешно сохранен: {Path.GetFileName(saveDialog.FileName)}";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SaveToDatabase()
        {
            if (signalPoints.Count == 0)
            {
                MessageBox.Show("Сначала сгенерируйте сигнал!", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (connection == null || connection.State != ConnectionState.Open)
            {
                MessageBox.Show("База данных недоступна. Используйте сохранение в Excel.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            try
            {
                double amplitude = double.Parse(txtAmplitude.Text);
                double frequency = double.Parse(txtFrequency.Text);
                int pointsCount = int.Parse(txtPoints.Text);
                int periods = int.Parse(txtPeriods.Text);
                string signalType = cmbSignalType.SelectedItem.ToString();

                string insertQuery = @"
                INSERT INTO Signals (
                    SignalType, Amplitude, Frequency, PointsCount, PeriodsCount,
                    MaxValue, MinValue, AvgValue, ZeroCrossings
                ) VALUES (
                    @SignalType, @Amplitude, @Frequency, @PointsCount, @PeriodsCount,
                    @MaxValue, @MinValue, @AvgValue, @ZeroCrossings
                )";

                using (var command = new SQLiteCommand(insertQuery, connection))
                {
                    command.Parameters.AddWithValue("@SignalType", signalType);
                    command.Parameters.AddWithValue("@Amplitude", amplitude);
                    command.Parameters.AddWithValue("@Frequency", frequency);
                    command.Parameters.AddWithValue("@PointsCount", pointsCount);
                    command.Parameters.AddWithValue("@PeriodsCount", periods);
                    command.Parameters.AddWithValue("@MaxValue", double.Parse(txtMaxValue.Text));
                    command.Parameters.AddWithValue("@MinValue", double.Parse(txtMinValue.Text));
                    command.Parameters.AddWithValue("@AvgValue", double.Parse(txtAvgValue.Text));
                    command.Parameters.AddWithValue("@ZeroCrossings", int.Parse(txtZeroCrossings.Text));

                    command.ExecuteNonQuery();
                }

                using (var command = new SQLiteCommand("SELECT last_insert_rowid()", connection))
                {
                    var lastId = command.ExecuteScalar();
                    txtStatus.Text = $"Сигнал успешно сохранен в базу данных! ID: {lastId}";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения в базу данных: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        protected override void OnClosed(EventArgs e)
        {
            connection?.Close();
            connection?.Dispose();
            base.OnClosed(e);
        }
        private string GetSignalTypeShortName(string signalType)
        {
            switch (signalType)
            {
                case "Синус": return "sine";
                case "Меандр": return "square";
                case "Треугольный": return "triangle";
                case "Пилообразный": return "sawtooth";
                default: return "signal";
            }
        }

        private void btnGenerate_Click(object sender, RoutedEventArgs e)
        {
            GenerateSignal();
        }

        private void btnSaveToExcel_Click(object sender, RoutedEventArgs e)
        {
            SaveToExcel();
        }

        private void btnSaveToDatabase_Click(object sender, RoutedEventArgs e)
        {
            SaveToDatabase();
        }
    }
}
