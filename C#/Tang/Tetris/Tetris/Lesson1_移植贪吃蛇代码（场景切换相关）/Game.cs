using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Tetris.Lesson1_移植贪吃蛇代码_场景切换相关_
{
    //场景枚举
    enum E_SceneType
    {
        Begin,
        Game,

        End,
    }


    internal class Game
    {
        public const int w = 50;
        public const int h = 35;

        public static ISceneUpdate nowScene;
        
        //初始化控制台
        public Game()
        {
            Console.CursorVisible = false;
            Console.SetWindowSize(w, h);
            Console.SetBufferSize(w, h);
        }

        //游戏开始的方法
        public void Start()
        {
            ChangeScene(E_SceneType.Begin);
            while (true)
            {
                nowScene?.update();
            }
        }

        //切换场景
        public static void ChangeScene(E_SceneType type)
        {
            Console.Clear();

            switch (type)
            {
                case E_SceneType.Begin:
                    nowScene = new BeginScene();
                    break;
                case E_SceneType.Game:
                    nowScene = new GameScene();
                    break;
                case E_SceneType.End:
                    nowScene = new EndScene();
                    break;
            }
        }
    }
}
