namespace Lesson17_练习题
{
    internal class Program
    {
        public static int weight = 100;
        public static int height = 50;

        static void Main(string[] args)
        {
            int updateIndex = 0;
            Console.SetWindowSize(weight, height);
            Console.SetBufferSize(weight, height);
            Console.CursorVisible = false;
            Block block = new Block(weight, height);

            while (true)
            {
                if (Console.KeyAvailable)
                {
                    switch (Console.ReadKey(true).Key)
                    {
                        case ConsoleKey.W:
                            block.dir = E_Dir.up;
                            break;
                        case ConsoleKey.S:
                            block.dir = E_Dir.down;
                            break;
                        case ConsoleKey.A:
                            block.dir = E_Dir.left;
                            break;
                        case ConsoleKey.D:
                            block.dir = E_Dir.right;
                            break;
                        default:
                            break;
                    }
                }

                if (updateIndex % 50000 == 0)
                {
                    block.Move();
                    block.Draw();

                    updateIndex = 0;
                }
                ++updateIndex;
            }
        }
    }

    enum E_Dir
    {
        up,
        down,
        left,
        right,
    }
    struct Position
    {
        public int posX;
        public int posY;
    }

    class Block
    {
        private Position pos;
        public E_Dir dir = E_Dir.up;

        public Block(int weight, int height)
        {
            pos.posX = weight / 2;
            pos.posY = height / 2;
            this.Draw();
        }

        public void Draw()
        {
            Console.SetCursorPosition(pos.posX, pos.posY);
            Console.WriteLine("■");
        }

        public void Move()
        {
            Console.SetCursorPosition(pos.posX, pos.posY);
            Console.Write("  ");

            switch (dir)
            {
                case E_Dir.up:
                    --pos.posY;
                    break;
                case E_Dir.down:
                    ++pos.posY;
                    break;
                case E_Dir.left:
                    pos.posX -= 2;
                    break;
                case E_Dir.right:
                    pos.posX += 2;
                    break;
                default:
                    break;
            }
        }
    }
}
