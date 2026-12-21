namespace Lesson17_多线程
{
    internal class Program
    {
        static bool isRunning = true;
        static void Main(string[] args)
        {
            Thread t = new Thread(NewThread);
            //t.IsBackground = true;
            t.Start();
            Console.ReadKey();
            isRunning = false;
            Console.ReadKey();
        }

        static void NewThread()
        {
            while (isRunning)
            {
                Console.WriteLine("哈哈哈哈哈哈哈哈哈");
            }
        }
    }
}
