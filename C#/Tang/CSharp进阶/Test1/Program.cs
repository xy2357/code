namespace Test1
{
    internal class Program
    {
        static void Main(string[] args)
        {
			int num;
			try
			{
				num = int.Parse(Console.ReadLine());
			}
			catch
			{

                Console.WriteLine("请输入数字");
				return;
			}

			switch (num)
			{
				default:
					break;
			}
		}
    }
}
