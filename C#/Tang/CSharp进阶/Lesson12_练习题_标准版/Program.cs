namespace Lesson12_练习题_标准版
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Heater h = new Heater();
            Alarm a = new Alarm();
            Display d = new Display();
            h.myEvent += a.OnAlarm;
            h.myEvent += d.Show;

            h.Heat();

            int? score = null;
            score = 0;
            int? aa = score;
        }
    }

    class Heater
    {
        public int temperature = 0;
        public event Action<int> myEvent;

        public void Heat()
        {
            int index = 0;
            while (true)
            {
                if (index % 10000000 == 0)
                {
                    if (temperature >= 95)
                    {
                        myEvent.Invoke(temperature);
                        break;
                    }
                    ++temperature;
                    index = 0;
                }
                ++index;
            }
        }
    }

    class Alarm
    {
        public void OnAlarm(int temperature)
        {
            Console.WriteLine("水开啦水开啦");
        }
    }

    class Display
    {
        public void Show(int temperature)
        {
            Console.WriteLine($"当前温度为{temperature}");
        }
    }
}
