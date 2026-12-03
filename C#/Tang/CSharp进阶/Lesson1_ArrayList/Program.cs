using System.Collections;

namespace Lesson1_ArrayList
{
    internal class Program
    {
        static void Main(string[] args)
        {
            ArrayList array = new ArrayList();

            array.Add(1);
            array.Add("true");
            array.Add(true);
            array.Remove(1);
            foreach (var item in array)
            {
                Console.WriteLine(item);
            }
            int index = array.IndexOf("true");
            Console.WriteLine(index);
            Console.WriteLine(array.Count);
        }
    }
}
