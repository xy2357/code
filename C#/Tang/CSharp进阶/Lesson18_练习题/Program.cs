//#define Unity5
//#define Unity2017
#define Unity2020

namespace Lesson18_练习题
{
    internal class Program
    {
        static void Main(string[] args)
        {
//#warning 哈哈哈哈
//#error 呵呵呵呵
        }

        static int Cal(int i, int j)
        {
#if Unity5
            return i + j;
#elif Unity2017
            return i * j;
#elif Unity2020
            return i - j;
#else
            return 0;
#endif
        }
    }
}