namespace Lesson16_协变逆变
{
    delegate T TestOut<out T>();
    delegate void TestIn<in T>(T t);

    //class Test<out T>
    //{

    //}

    interface InterfaceTest<out T>
    {

    }

    internal class Program
    {
        static void Main(string[] args)
        {
            TestOut<Son> os = () =>
            {
                return new Son();
            };

            TestOut<Father> of = os;

            TestIn<Father> iF = (value) =>
            {

            };

            TestIn<Son> iS = iF;
        }
    }

class Father
    {

    }

class Son : Father
    {

    }
}
