using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace 贪吃蛇.Lesson1
{
    /// <summary>
    /// 场景枚举
    /// </summary>
    enum E_SceneType
    {
        Begin,
        Game,
        End,
    }

    internal class Game
    {
        //游戏窗口宽高
        public int w = 80;
        public int h = 20;
        //当前选中的场景
        public ISceneUpdate nowScene;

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
            while (true)
            {
                if (nowScene != null)
                {
                    nowScene.Update();
                }
            }
        }

        public void ChangScene(E_SceneType type)
        {
            Console.Clear();

            switch (type)
            {
                case E_SceneType.Begin:
                    break;
                case E_SceneType.Game:
                    break;
                case E_SceneType.End:
                    break;
            }
        }
    }
}
