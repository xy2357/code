using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Tetris.Lesson1_移植贪吃蛇代码_场景切换相关_
{
    internal class BeginScene : BeginOrEndBaseScene
    {

        public BeginScene()
        {
            strTitle = "Tetris";
            strOne = "开始游戏";
        }
        public override void EnterJDoSomething()
        {
            if (nowSelIndex == 0)
            {
                Game.ChangeScene(E_SceneType.Game);
            }
            else
            {
                Environment.Exit(0);
            }
        }
    }
}
