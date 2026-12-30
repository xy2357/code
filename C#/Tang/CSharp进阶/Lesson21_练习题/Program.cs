using System.Collections;

namespace Lesson21_练习题
{
    internal class Program
    {
        static void Main(string[] args)
        {
            string[] strs = { "1", "2", "3", "4" };
            MyClass<string> myClass = new MyClass<string>(strs);
            foreach (var item in myClass)
            {
                Console.WriteLine(item);
            }
        }
    }

    class MyClass<T> : IEnumerable, IEnumerator
    {
        public T[] list;
        private int index;
        public MyClass(T[] list)
        {
            this.list = list;
        }

        public object Current => list[index];

        public IEnumerator GetEnumerator()
        {
            //this.Reset();
            //return this;
            for (int i = 0; i < list.Length; i++)
            {
                yield return list[i];
            }
        }

        public bool MoveNext()
        {
            ++index;
            return index < list.Length;
        }

        public void Reset()
        {
            index = -1;
        }
    }
}
