using System.Collections;

namespace Lesson4_Hashtable
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Hashtable hashTable = new Hashtable();
            hashTable.Add(1, "111");
            hashTable.Add(2, "222");
            hashTable.Add(3, "333");

            foreach (DictionaryEntry item in hashTable)
            {
                Console.WriteLine($"{item.Key},{item.Value}");
            }
        }
    }
}
