using NUnit.Framework;
using System;
using System.IO;
using System.Linq;
using System.Data.SQLite;

namespace Тесты
{
    public class Tests
    {
        private SignalGenerator _generator;
        private SignalProcessor _processor;
        private SignalRepository _repository;
        private string _testFilePath;

        [SetUp]
        public void Setup()
        {
            _generator = new SignalGenerator();
            _processor = new SignalProcessor();
            _repository = new SignalRepository();
            _testFilePath = Path.Combine(Path.GetTempPath(), $"test_signal_{Guid.NewGuid()}.db");
        }

        [TearDown]
        public void Cleanup()
        {
            if (File.Exists(_testFilePath))
                File.Delete(_testFilePath);
        }

        //Тест корректности генерации синусоиды

        [Test]
        public void GenerateSineWave_ValidParameters_ReturnsCorrectSineWave()
        {
            double amplitude = 2.0;
            double frequency = 5.0;
            double sampleRate = 1000;
            double duration = 0.1;

            var result = _generator.GenerateSineWave(amplitude, frequency, sampleRate, duration);

            Assert.IsNotNull(result);
            Assert.AreEqual(100, result.Length);
            Assert.LessOrEqual(result.Max(), amplitude + 0.001);
            Assert.GreaterOrEqual(result.Min(), -amplitude - 0.001);
        }

        //Тест корректности генерации меандра
        [Test]
        public void GenerateSquareWave_ValidParameters_ReturnsCorrectSquareWave()
        {
            double amplitude = 3.0;
            double frequency = 2.0;
            double sampleRate = 800;
            double duration = 0.5;

            var result = _generator.GenerateSquareWave(amplitude, frequency, sampleRate, duration);

            Assert.IsNotNull(result);
            Assert.AreEqual(400, result.Length);
            Assert.IsTrue(result.All(x => Math.Abs(x - amplitude) < 0.001 ||
                                        Math.Abs(x + amplitude) < 0.001));
        }

        //Тест валидации входных параметров
        [Test]
        public void GenerateSineWave_InvalidParameters_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() =>
                _generator.GenerateSineWave(-1, 1, 1000, 1));
        }

        //Тест функций обработки сигналов
        [Test]
        public void CalculateStatistics_ValidData_ReturnsCorrectValues()
        {
            double[] testData = { -3.0, -1.5, 0.0, 2.0, 4.5 };

            var max = _processor.CalculateMaximum(testData);
            var min = _processor.CalculateMinimum(testData);
            var average = _processor.CalculateAverage(testData);

            Assert.AreEqual(4.5, max);
            Assert.AreEqual(-3.0, min);
            Assert.AreEqual(0.4, average, 0.001);
        }

        //Тест сохранения файлов
        [Test]
        public void SaveToDatabase_ValidData_CreatesFileWithData()
        {
            double[] testData = { 1.1, 2.2, 3.3, 4.4, 5.5 };
            string signalName = "TestSignal";

            _repository.SaveToDatabase(testData, signalName, _testFilePath);

            Assert.IsTrue(File.Exists(_testFilePath));
            var fileInfo = new FileInfo(_testFilePath);
            Assert.Greater(fileInfo.Length, 0);
        }
    }

    public class SignalGenerator
    {
        public double[] GenerateSineWave(double amplitude, double frequency, double sampleRate, double duration)
        {
            ValidateParameters(amplitude, frequency, sampleRate, duration);

            int samples = (int)(sampleRate * duration);
            if (samples < 10)
                throw new ArgumentException("Duration too short for meaningful signal");

            double[] result = new double[samples];
            double angularFrequency = 2 * Math.PI * frequency;

            for (int i = 0; i < samples; i++)
            {
                double time = i / sampleRate;
                result[i] = amplitude * Math.Sin(angularFrequency * time);
            }

            return result;
        }

        public double[] GenerateSquareWave(double amplitude, double frequency, double sampleRate, double duration, double dutyCycle = 0.5)
        {
            ValidateParameters(amplitude, frequency, sampleRate, duration);

            if (dutyCycle <= 0 || dutyCycle >= 1)
                throw new ArgumentException("Duty cycle must be between 0 and 1");

            int samples = (int)(sampleRate * duration);
            double[] result = new double[samples];
            double period = 1.0 / frequency;

            for (int i = 0; i < samples; i++)
            {
                double time = i / sampleRate;
                double phase = time / period;
                double fractionalPhase = phase - Math.Floor(phase);

                result[i] = fractionalPhase < dutyCycle ? amplitude : -amplitude;
            }

            return result;
        }

        private void ValidateParameters(double amplitude, double frequency, double sampleRate, double duration)
        {
            if (amplitude <= 0) throw new ArgumentException("Amplitude must be positive");
            if (frequency <= 0) throw new ArgumentException("Frequency must be positive");
            if (sampleRate <= 0) throw new ArgumentException("Sample rate must be positive");
            if (duration <= 0) throw new ArgumentException("Duration must be positive");
        }
    }

    public class SignalProcessor
    {
        public double CalculateMaximum(double[] data)
        {
            if (data == null || data.Length == 0)
                throw new ArgumentException("Data cannot be null or empty");

            return data.Max();
        }

        public double CalculateMinimum(double[] data)
        {
            if (data == null || data.Length == 0)
                throw new ArgumentException("Data cannot be null or empty");

            return data.Min();
        }

        public double CalculateAverage(double[] data)
        {
            if (data == null || data.Length == 0)
                throw new ArgumentException("Data cannot be null or empty");

            return data.Average();
        }
    }

    public class SignalRepository
    {
        public void SaveToDatabase(double[] data, string signalName, string filePath)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            if (data.Length == 0) throw new ArgumentException("Data cannot be empty");
            if (string.IsNullOrEmpty(signalName)) throw new ArgumentException("Signal name is required");
            if (string.IsNullOrEmpty(filePath)) throw new ArgumentException("File path is required");

            string connectionString = $"Data Source={filePath};Version=3;";

            using (var connection = new SQLiteConnection(connectionString))
            {
                connection.Open();

                string createTableSql = @"
                    CREATE TABLE IF NOT EXISTS Signals (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Name TEXT NOT NULL,
                        Data TEXT NOT NULL,
                        CreatedDate DATETIME DEFAULT CURRENT_TIMESTAMP
                    )";

                using (var command = new SQLiteCommand(createTableSql, connection))
                {
                    command.ExecuteNonQuery();
                }

                string dataString = string.Join(";", data);
                string insertSql = "INSERT INTO Signals (Name, Data) VALUES (@name, @data)";

                using (var command = new SQLiteCommand(insertSql, connection))
                {
                    command.Parameters.AddWithValue("@name", signalName);
                    command.Parameters.AddWithValue("@data", dataString);
                    command.ExecuteNonQuery();
                }
            }
        }

        public double[] LoadFromDatabase(string filePath, string signalName)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException("Database file not found");

            string connectionString = $"Data Source={filePath};Version=3;";

            using (var connection = new SQLiteConnection(connectionString))
            {
                connection.Open();

                string selectSql = "SELECT Data FROM Signals WHERE Name = @name ORDER BY Id DESC LIMIT 1";

                using (var command = new SQLiteCommand(selectSql, connection))
                {
                    command.Parameters.AddWithValue("@name", signalName);

                    var result = command.ExecuteScalar();
                    if (result == null) return null;

                    string dataString = result.ToString();
                    return dataString.Split(';').Select(double.Parse).ToArray();
                }
            }
        }
    }
}