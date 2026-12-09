namespace Lesson12_练习题
{
    internal class Program
    {
        static void Main(string[] args)
        {
            WaterHeater wh = new WaterHeater();
            wh.onAlarm += wh.Alarm;
            wh.onShow += wh.Show;

            wh.Heat();
        }
    }

    class WaterHeater : Heater, Alarm, Show
    {
        public int tempetature = 0;
        int count = 0;
        public event Action onAlarm;
        public event Action onShow;

        public void Alarm()
        {
            Console.WriteLine("报警啦！报警啦！");
        }

        public void Heat()
        {
            while (true)
            {
                ++count;
                if (count % 10000000 == 0)
                {
                    if (tempetature >= 95)
                    {
                        onShow.Invoke();
                        onAlarm.Invoke();
                        break;
                    }
                    ++tempetature;
                    count = 0;
                }
            }
        }

        public void Show()
        {
            Console.WriteLine($"现在温度是{tempetature}");
        }
    }

    interface Heater
    {
        void Heat();
    }

    interface Alarm
    {
        void Alarm();
    }
    interface Show
    {
        void Show();
    }
}
