namespace Lesson16_协变逆变2
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Cat a = new Cat();
            a.Name = "小王";

            List<Cat> cats = new List<Cat>();
            cats.Add(a);
            PrintAll(animals);
        }

        static void PrintAll(List<Animal> animals)
        {
            foreach (var animal in animals)
            {
                Console.WriteLine(animal.Name);
            }
        }
    }

    class Animal
    {
        public string Name { get; set; }
    }

    class Cat : Animal
    {
        public string Name { get; set; }
    }
}
