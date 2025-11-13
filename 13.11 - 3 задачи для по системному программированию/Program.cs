using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace MultiTaskDemo
{
    class Program
    {
        static async Task Main()
        {
            Console.WriteLine("Выберите задачу для запуска:");
            Console.WriteLine("1 - Асинхронный загрузчик файлов");
            Console.WriteLine("2 - Банк с мьютексом");
            Console.WriteLine("3 - Принтер с семафором");
            Console.Write("Ваш выбор: ");

            string choice = Console.ReadLine();
            Console.WriteLine();

            switch (choice)
            {
                case "1":
                    await RunAsyncTaskLoader();
                    break;

                case "2":
                    await RunBankAccountSimulation();
                    break;

                case "3":
                    await RunPrinterSimulation();
                    break;

                default:
                    Console.WriteLine("Некорректный выбор. Завершение программы.");
                    break;
            }

            Console.WriteLine("\nНажмите любую клавишу для выхода...");
            Console.ReadKey();
        }

        private static readonly ThreadLocal<Random> threadRandom = new(() => new Random());

        private static async Task RunAsyncTaskLoader()
        {
            Console.WriteLine("Асинхронный загрузчик файлов \n");

            string[] taskNames = { "TaskA", "TaskB", "TaskA", "TaskC" };
            var results = await RunTasksAsync(taskNames);

            Console.WriteLine("Результаты выполнения задач:");
            foreach (var kvp in results)
                Console.WriteLine($"{kvp.Key}: {kvp.Value} мс");
        }

        private static async Task<Dictionary<string, int>> RunTasksAsync(string[] taskNames)
        {
            var tasks = taskNames
                .Select((name, index) => RunSingleTaskAsync(name, index))
                .ToArray();

            var results = await Task.WhenAll(tasks);
            return results.ToDictionary(r => r.name, r => r.duration);
        }

        private static async Task<(string name, int duration)> RunSingleTaskAsync(string name, int index)
        {
            int delay = threadRandom.Value!.Next(100, 1001);
            await Task.Delay(delay);
            return ($"{name}_{index}", delay);
        }

        class BankAccount
        {
            private readonly Mutex mutex = new();
            public int Balance { get; private set; }

            public void Deposit(int amount, int userId, int transactionId)
            {
                mutex.WaitOne();
                try
                {
                    Console.WriteLine($"[Пользователь {userId}] Транзакция {transactionId}: пополнение +{amount}...");
                    Thread.Sleep(300);
                    Balance += amount;
                    Console.WriteLine($"[Пользователь {userId}] Транзакция {transactionId} завершена. Баланс: {Balance}");
                }
                finally
                {
                    mutex.ReleaseMutex();
                }
            }

            public void Withdraw(int amount, int userId, int transactionId)
            {
                mutex.WaitOne();
                try
                {
                    Console.WriteLine($"[Пользователь {userId}] Транзакция {transactionId}: попытка снять {amount}...");
                    Thread.Sleep(300);
                    if (Balance >= amount)
                    {
                        Balance -= amount;
                        Console.WriteLine($"[Пользователь {userId}] Транзакция {transactionId} завершена. Баланс: {Balance}");
                    }
                    else
                    {
                        Console.WriteLine($"[Пользователь {userId}] Транзакция {transactionId} отклонена — недостаточно средств (Баланс: {Balance})");
                    }
                }
                finally
                {
                    mutex.ReleaseMutex();
                }
            }
        }
        private static async Task RunBankAccountSimulation()
        {
            Console.WriteLine("=== Задача 2: Банк с мьютексом (параллельный старт, последовательные транзакции) ===\n");

            var account = new BankAccount();
            var random = new Random();
            var tasks = new Task[10];

            Console.WriteLine("▶ Все пользователи готовы. Начинаем выполнение транзакций одновременно!\n");


            for (int i = 0; i < 10; i++)
            {
                int userId = i + 1;
                tasks[i] = Task.Run(() =>
                {
                    for (int j = 0; j < 100; j++)
                    {
                        bool deposit = random.Next(2) == 0;
                        if (deposit)
                            account.Deposit(10, userId, j + 1);
                        else
                            account.Withdraw(10, userId, j + 1);
                    }
                });
            }

            await Task.WhenAll(tasks);

            Console.WriteLine("\n Все пользователи завершили свои транзакции.");

        }

        private static readonly SemaphoreSlim semaphore = new(3);
        private static readonly Random globalRandom = new();

        private static async Task RunPrinterSimulation()
        {
            Console.WriteLine("Принтер с семафором\n");

            var tasks = new Task[20];
            for (int i = 0; i < 20; i++)
            {
                int employeeId = i + 1;
                tasks[i] = Task.Run(() => PrintDocumentAsync(employeeId));
            }

            await Task.WhenAll(tasks);
            Console.WriteLine("\nВсе сотрудники закончили печать.");
        }

        private static async Task PrintDocumentAsync(int employeeId)
        {
            await semaphore.WaitAsync();
            try
            {
                Console.WriteLine($"Сотрудник {employeeId} начал печать.");
                int printTime = globalRandom.Next(1000, 3001);
                await Task.Delay(printTime);
                Console.WriteLine($"Сотрудник {employeeId} закончил печать (время: {printTime} мс).");
            }
            finally
            {
                semaphore.Release();
            }
        }
    }
}