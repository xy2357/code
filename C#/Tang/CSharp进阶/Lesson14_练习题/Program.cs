namespace Lesson14_练习题
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Print()();
        }

        static Action Print()
        {
            Action action = null;
            for (int i = 1; i <= 10; i++)
            {
                int index = i;
                action += () => { Console.WriteLine(index); };
            }
            return action;
        }
    }
}
