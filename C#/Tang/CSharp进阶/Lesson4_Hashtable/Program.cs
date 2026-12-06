using System.Collections;

namespace Lesson4_Hashtable
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Hashtable h = new Hashtable();
            h.Add(1, "a");
            h.Add(2, "b");
            h.Add(3, "c");
            h.Add(4, "d");

            IDictionaryEnumerator myEnumertor = h.GetEnumerator();
            while (myEnumertor.MoveNext() == true)
            {
                Console.WriteLine(myEnumertor.Current);
            }
        }
    }
}
