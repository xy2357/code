namespace Lesson16_练习题
{
    delegate T FuncOut<out T>();
    delegate void FuncIn<in T>(T t);


    internal class Program
    {
        static void Main(string[] args)
        {
            FuncOut<Son> fs = () =>
            {
                return new Son();
            };

            FuncOut<Father> ff = fs;


            Father f = ff();


            FuncIn<Father> fif = (value) =>
            {

            };
            
            FuncIn<Son> fis = fif;

            fis(new Son());
           


        }
    }

    class Father
    {

    }

    class Son : Father
    {

    }
}
