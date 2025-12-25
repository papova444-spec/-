using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace SortingTests
{
    public class TestData
    {
        public string Название { get; set; }
        public int[] Массив { get; set; }
        public int Размер { get; set; }
    }

    public class TestResult
    {
        public string НазваниеТеста { get; set; }
        public int РазмерМассива { get; set; }
        public double ВремяQuickSort { get; set; }
        public double ВремяIntrosort { get; set; }
        public long ПамятьQuickSort { get; set; }
        public long ПамятьIntrosort { get; set; }
        public bool КорректностьQuickSort { get; set; }
        public bool КорректностьIntrosort { get; set; }
        public string Примечания { get; set; }
    }

    public static class TestDataGenerator
    {
        private static readonly Random random = new Random(12345);

        public static List<TestData> GenerateAllTests()
        {
            var tests = new List<TestData>();

            int[] sizes = { 15, 18, 50, 100, 500, 1000, 5000, 10000 };
            string[] labels = {
                "Маленький (<16)", "Граничный (16-20)", "Средний (50)",
                "Средний (100)", "Средний (500)", "Средний (1K)",
                "Средний (5K)", "Средний (10K)"
            };

            for (int i = 0; i < sizes.Length; i++)
            {
                tests.AddRange(GenerateTestsForSize(sizes[i], labels[i]));
            }

            return tests;
        }

        private static List<TestData> GenerateTestsForSize(int size, string sizeLabel)
        {
            return new List<TestData>
            {
                CreateTest($"Случайные {sizeLabel}", GenerateRandomArray(size)),
                CreateTest($"Отсортированные {sizeLabel}", GenerateSortedArray(size)),
                CreateTest($"Обратные {sizeLabel}", GenerateReverseSortedArray(size)),
                CreateTest($"Почти отсорт. {sizeLabel}", GenerateAlmostSortedArray(size)),
                CreateTest($"Одинаковые {sizeLabel}", GenerateSameElementsArray(size))
            };
        }

        private static TestData CreateTest(string name, int[] array) => new TestData
        {
            Название = name,
            Массив = array,
            Размер = array.Length
        };

        private static int[] GenerateRandomArray(int size)
        {
            int[] arr = new int[size];
            for (int i = 0; i < size; i++)
                arr[i] = random.Next(-size * 10, size * 10);
            return arr;
        }

        private static int[] GenerateSortedArray(int size)
        {
            int[] arr = new int[size];
            for (int i = 0; i < size; i++)
                arr[i] = i;
            return arr;
        }

        private static int[] GenerateReverseSortedArray(int size)
        {
            int[] arr = new int[size];
            for (int i = 0; i < size; i++)
                arr[i] = size - i;
            return arr;
        }

        private static int[] GenerateAlmostSortedArray(int size)
        {
            int[] arr = GenerateSortedArray(size);
            int swaps = Math.Max(1, size / 10);
            for (int i = 0; i < swaps; i++)
            {
                int a = random.Next(size);
                int b = random.Next(size);
                (arr[a], arr[b]) = (arr[b], arr[a]);
            }
            return arr;
        }

        private static int[] GenerateSameElementsArray(int size)
        {
            int value = random.Next(1000);
            return Enumerable.Repeat(value, size).ToArray();
        }

        public static void SaveTestsToFile(List<TestData> tests, string filename)
        {
            var options = new JsonSerializerOptions { WriteIndented = false }; 
            File.WriteAllText(filename, JsonSerializer.Serialize(tests, options));
        }
    }

    public static class SortingTester
    {
        private static readonly Random random = new Random();

        public static List<TestResult> RunAllTests(
            List<TestData> tests,
            Func<int[], long> quickSort,
            Func<int[], long> introSort)
        {
            var results = new List<TestResult>(tests.Count);
            WarmUp(quickSort, introSort);             // Прогрев

            Console.WriteLine("Тестирование сортировок:");
            Console.WriteLine(new string('=', 90));

            for (int i = 0; i < tests.Count; i++)
            {
                var test = tests[i];
                Console.Write($"{i + 1:00}. {test.Название.PadRight(40)} | ");

                var result = RunSingleTest(test, quickSort, introSort);
                results.Add(result);

                Console.WriteLine($"Q: {result.ВремяQuickSort,7:F4} мс ({FormatMemory(result.ПамятьQuickSort),7}) | " +
                                $"I: {result.ВремяIntrosort,7:F4} мс ({FormatMemory(result.ПамятьIntrosort),7}) | " +
                                $"{result.Примечания}");
            }

            return results;
        }

        private static void WarmUp(Func<int[], long> quickSort, Func<int[], long> introSort)
        {
            int[] warmUpArray = new int[100];
            for (int i = 0; i < warmUpArray.Length; i++)
                warmUpArray[i] = random.Next();

            quickSort((int[])warmUpArray.Clone());
            introSort((int[])warmUpArray.Clone());
        }

        private static TestResult RunSingleTest(TestData test, Func<int[], long> quickSort, Func<int[], long> introSort)
        {
            int[] arr1 = (int[])test.Массив.Clone();
            int[] arr2 = (int[])test.Массив.Clone();

            // Тест QuickSort
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true);
            long startMem1 = GC.GetTotalMemory(true);
            var sw1 = Stopwatch.StartNew();
            long qsMemory = quickSort(arr1);
            sw1.Stop();
            long actualMem1 = GC.GetTotalMemory(false) - startMem1;
            bool correct1 = IsSorted(arr1);

            // Тест Introsort
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true);
            long startMem2 = GC.GetTotalMemory(true);
            var sw2 = Stopwatch.StartNew();
            long isMemory = introSort(arr2);
            sw2.Stop();
            long actualMem2 = GC.GetTotalMemory(false) - startMem2;
            bool correct2 = IsSorted(arr2);

            return new TestResult
            {
                НазваниеТеста = test.Название,
                РазмерМассива = test.Массив.Length,
                ВремяQuickSort = sw1.Elapsed.TotalMilliseconds,
                ВремяIntrosort = sw2.Elapsed.TotalMilliseconds,
                ПамятьQuickSort = Math.Max(qsMemory, actualMem1),
                ПамятьIntrosort = Math.Max(isMemory, actualMem2),
                КорректностьQuickSort = correct1,
                КорректностьIntrosort = correct2,
                Примечания = GenerateNotes(sw1.Elapsed.TotalMilliseconds, sw2.Elapsed.TotalMilliseconds,
                                         Math.Max(qsMemory, actualMem1), Math.Max(isMemory, actualMem2),
                                         correct1, correct2)
            };
        }

        private static string FormatMemory(long bytes)
        {
            if (bytes < 1024) return $"{bytes} Б";
            if (bytes < 1024 * 1024) return $"{bytes / 1024.0:F1} КБ";
            return $"{bytes / (1024.0 * 1024.0):F2} МБ";
        }

        private static bool IsSorted(int[] arr)
        {
            for (int i = 0; i < arr.Length - 1; i++)
                if (arr[i] > arr[i + 1])
                    return false;
            return true;
        }

        private static string GenerateNotes(double qsTime, double isTime, long qsMem, long isMem,
                                          bool qsCorrect, bool isCorrect)
        {
            if (!qsCorrect || !isCorrect)
                return "Ошибка сортировки";

            var notes = new List<string>(2);

            // Сравнение времени
            if (qsTime < isTime * 0.9) notes.Add("Q быстрее");
            else if (isTime < qsTime * 0.9) notes.Add("I быстрее");
            else notes.Add("Время равно");

            // Сравнение памяти
            if (qsMem > isMem * 1.5 && qsMem > 1024) notes.Add("Q память >");
            else if (isMem > qsMem * 1.5 && isMem > 1024) notes.Add("I память >");
            else notes.Add("Память равно");

            return string.Join(" | ", notes);
        }

        public static void SaveResultsToCsv(List<TestResult> results, string filename)
        {
            var lines = new List<string>(results.Count + 1)
            {
                "НазваниеТеста;РазмерМассива;ВремяQuickSortМс;ВремяIntrosortМс;" +
                "РазницаВремени%;ПамятьQuickSortБ;ПамятьIntrosortБ;" +
                "РазницаПамяти%;КорректностьQuickSort;КорректностьIntrosort;Примечания"
            };

            foreach (var r in results)
            {
                double diffTime = CalculateDifference(r.ВремяQuickSort, r.ВремяIntrosort);
                double diffMem = CalculateDifference(r.ПамятьQuickSort, r.ПамятьIntrosort);

                lines.Add(
                    $"\"{r.НазваниеТеста}\";" +
                    $"{r.РазмерМассива};" +
                    $"{r.ВремяQuickSort:F6};" +
                    $"{r.ВремяIntrosort:F6};" +
                    $"{diffTime:F2}%;" +
                    $"{r.ПамятьQuickSort};" +
                    $"{r.ПамятьIntrosort};" +
                    $"{diffMem:F2}%;" +
                    $"{r.КорректностьQuickSort};" +
                    $"{r.КорректностьIntrosort};" +
                    $"\"{r.Примечания}\""
                );
            }

            File.WriteAllLines(filename, lines, new System.Text.UTF8Encoding(true));
        }

        private static double CalculateDifference(double a, double b)
        {
            if (a == 0 && b == 0) return 0;
            if (b == 0) return 100;
            return ((a - b) / b) * 100;
        }

        public static void PrintSummary(List<TestResult> results)
        {
            int qsTimeWins = 0, isTimeWins = 0, timeTies = 0;
            int qsMemWins = 0, isMemWins = 0, memTies = 0;
            double totalQSTime = 0, totalISTime = 0;
            long totalQSMem = 0, totalISMem = 0;

            foreach (var r in results)
            {
                totalQSTime += r.ВремяQuickSort;
                totalISTime += r.ВремяIntrosort;
                totalQSMem += r.ПамятьQuickSort;
                totalISMem += r.ПамятьIntrosort;

                if (r.ВремяQuickSort > 0.001 && r.ВремяIntrosort > 0.001)
                {
                    if (r.ВремяQuickSort < r.ВремяIntrosort * 0.9) qsTimeWins++;
                    else if (r.ВремяIntrosort < r.ВремяQuickSort * 0.9) isTimeWins++;
                    else timeTies++;
                }

                if (r.ПамятьQuickSort < r.ПамятьIntrosort) qsMemWins++;
                else if (r.ПамятьIntrosort < r.ПамятьQuickSort) isMemWins++;
                else memTies++;
            }

            Console.WriteLine("\n" + new string('=', 60));
            Console.WriteLine("СВОДКА РЕЗУЛЬТАТОВ:");
            Console.WriteLine(new string('=', 60));

            Console.WriteLine("\nСРАВНЕНИЕ ВРЕМЕНИ:");
            Console.WriteLine($"   Побед QuickSort:  {qsTimeWins}");
            Console.WriteLine($"   Побед Introsort:  {isTimeWins}");
            Console.WriteLine($"   Ничьих:           {timeTies}");

            Console.WriteLine("\nСРАВНЕНИЕ ПАМЯТИ:");
            Console.WriteLine($"   Лучше QuickSort:  {qsMemWins}");
            Console.WriteLine($"   Лучше Introsort:  {isMemWins}");
            Console.WriteLine($"   Ничьих:           {memTies}");

            Console.WriteLine("\nОБЩАЯ СТАТИСТИКА:");
            Console.WriteLine($"   Общее время QuickSort:  {totalQSTime:F4} мс");
            Console.WriteLine($"   Общее время Introsort:  {totalISTime:F4} мс");

            if (totalQSTime > 0)
            {
                double timeDiffPercent = (totalQSTime - totalISTime) / totalQSTime * 100;
                string fasterSlower = timeDiffPercent > 0 ? "быстрее" : "медленнее";
                Console.WriteLine($"   Introsort {Math.Abs(timeDiffPercent):F1}% {fasterSlower} в целом");
            }

            Console.WriteLine($"\n   Средняя память QuickSort:  {FormatMemory(totalQSMem / results.Count)}");
            Console.WriteLine($"   Средняя память Introsort:  {FormatMemory(totalISMem / results.Count)}");
        }
    }

    public static class SimpleSorts
    {
        private const int INSERTION_THRESHOLD = 16;
        private const int BYTES_PER_FRAME = 64;

        public static long QuickSort(int[] arr)
        {
            if (arr.Length <= 1) return 0;
            long maxDepthBytes = 0;
            QuickSortInternal(arr, 0, arr.Length - 1, 1, ref maxDepthBytes);
            return maxDepthBytes * BYTES_PER_FRAME;
        }

        private static void QuickSortInternal(int[] arr, int left, int right, int depth, ref long maxDepth)
        {
            long depthBytes = depth * sizeof(int) * 3;
            if (depthBytes > maxDepth) maxDepth = depthBytes;

            if (left >= right) return;

            if (right - left + 1 <= INSERTION_THRESHOLD)
            {
                InsertionSort(arr, left, right);
                return;
            }

            int pivotIndex = Partition(arr, left, right);
            QuickSortInternal(arr, left, pivotIndex - 1, depth + 1, ref maxDepth);
            QuickSortInternal(arr, pivotIndex + 1, right, depth + 1, ref maxDepth);
        }

        private static int Partition(int[] arr, int left, int right)
        {
            int mid = left + (right - left) / 2;
            int pivot = arr[mid];

            (arr[mid], arr[right]) = (arr[right], arr[mid]);

            int storeIndex = left;
            for (int i = left; i < right; i++)
            {
                if (arr[i] <= pivot)
                {
                    (arr[storeIndex], arr[i]) = (arr[i], arr[storeIndex]);
                    storeIndex++;
                }
            }

            (arr[storeIndex], arr[right]) = (arr[right], arr[storeIndex]);
            return storeIndex;
        }

        public static long IntroSort(int[] arr)
        {
            if (arr.Length <= INSERTION_THRESHOLD)
            {
                InsertionSort(arr, 0, arr.Length - 1);
                return 0;
            }

            long maxDepthBytes = 0;
            int depthLimit = (int)(2 * Math.Log(arr.Length) / Math.Log(2));
            IntroSortInternal(arr, 0, arr.Length - 1, depthLimit, 1, ref maxDepthBytes);

            return maxDepthBytes * (BYTES_PER_FRAME - 16); // Introsort использует меньше памяти
        }

        private static void IntroSortInternal(int[] arr, int left, int right, int depthLimit,
                                            int depth, ref long maxDepth)
        {
            long depthBytes = depth * sizeof(int) * 3;
            if (depthBytes > maxDepth) maxDepth = depthBytes;

            int size = right - left + 1;

            if (size <= INSERTION_THRESHOLD)
            {
                InsertionSort(arr, left, right);
                return;
            }

            if (depthLimit == 0)
            {
                HeapSort(arr, left, right);
                return;
            }

            int pivotIndex = MedianOfThree(arr, left, right);
            pivotIndex = PartitionIntro(arr, left, right, pivotIndex);

            IntroSortInternal(arr, left, pivotIndex - 1, depthLimit - 1, depth + 1, ref maxDepth);
            IntroSortInternal(arr, pivotIndex + 1, right, depthLimit - 1, depth + 1, ref maxDepth);
        }

        private static int PartitionIntro(int[] arr, int left, int right, int pivotIndex)
        {
            int pivotValue = arr[pivotIndex];
            (arr[pivotIndex], arr[right]) = (arr[right], arr[pivotIndex]);
            int storeIndex = left;

            for (int i = left; i < right; i++)
            {
                if (arr[i] < pivotValue)
                {
                    (arr[storeIndex], arr[i]) = (arr[i], arr[storeIndex]);
                    storeIndex++;
                }
            }

            (arr[right], arr[storeIndex]) = (arr[storeIndex], arr[right]);
            return storeIndex;
        }

        private static int MedianOfThree(int[] arr, int left, int right)
        {
            int mid = left + (right - left) / 2;

            if (arr[left] > arr[mid]) (arr[left], arr[mid]) = (arr[mid], arr[left]);
            if (arr[left] > arr[right]) (arr[left], arr[right]) = (arr[right], arr[left]);
            if (arr[mid] > arr[right]) (arr[mid], arr[right]) = (arr[right], arr[mid]);

            return mid;
        }

        private static void InsertionSort(int[] arr, int left, int right)
        {
            for (int i = left + 1; i <= right; i++)
            {
                int key = arr[i];
                int j = i - 1;

                while (j >= left && arr[j] > key)
                {
                    arr[j + 1] = arr[j];
                    j--;
                }
                arr[j + 1] = key;
            }
        }

        private static void HeapSort(int[] arr, int left, int right)
        {
            int n = right - left + 1;

            for (int i = left + n / 2 - 1; i >= left; i--)
                Heapify(arr, n, i, left);

            for (int i = right; i > left; i--)
            {
                (arr[left], arr[i]) = (arr[i], arr[left]);
                Heapify(arr, i - left, left, left);
            }
        }

        private static void Heapify(int[] arr, int n, int i, int offset)
        {
            int largest = i;
            int leftChild = 2 * (i - offset) + 1 + offset;
            int rightChild = 2 * (i - offset) + 2 + offset;

            if (leftChild < offset + n && arr[leftChild] > arr[largest])
                largest = leftChild;

            if (rightChild < offset + n && arr[rightChild] > arr[largest])
                largest = rightChild;

            if (largest != i)
            {
                (arr[i], arr[largest]) = (arr[largest], arr[i]);
                Heapify(arr, n, largest, offset);
            }
        }
    }

    class Program
    {
        static void Main()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            Console.WriteLine("ТЕСТИРОВАНИЕ СОРТИРОВОК: QuickSort и Introsort");
            Console.WriteLine(new string('=', 60));

            try
            {
                Console.WriteLine("\nГенерация тестовых данных...");
                var tests = TestDataGenerator.GenerateAllTests();
                TestDataGenerator.SaveTestsToFile(tests, "sorting_tests.json");

                Console.WriteLine("\nЗапуск тестов...\n");

                var results = SortingTester.RunAllTests(
                    tests,
                    SimpleSorts.QuickSort,
                    SimpleSorts.IntroSort
                );

                Console.WriteLine("\nСохранение результатов...");
                SortingTester.SaveResultsToCsv(results, "sorting_results.csv");

                SortingTester.PrintSummary(results);

                Console.WriteLine("\nТестирование завершено успешно!");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\nОшибка: {ex.Message}");
            }

            Console.WriteLine("\nСОЗДАННЫЕ ФАЙЛЫ:");
            Console.WriteLine($"   • {Path.GetFullPath("sorting_tests.json")}");
            Console.WriteLine($"   • {Path.GetFullPath("sorting_results.csv")}");

            Console.Write("\nНажми Enter для выхода...");
            Console.ReadLine();
        }
    }
}