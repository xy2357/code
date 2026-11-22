namespace 接口练习题
{
    #region 题目一
    interface IRegard
    {
        void Regard();
    }

    class People : IRegard
    {
        public void Regard()
        {
            Console.WriteLine("在派出所登记");
        }
    }

    class Car : IRegard
    {
        public void Regard()
        {
            Console.WriteLine("在车管所登记");
        }
    }

    class House : IRegard
    {
        public void Regard()
        {
            Console.WriteLine("在房管局登记");
        }
    }

    #endregion

    #region 题目二
    interface IFly
    {
        public void Fly();
    }

    interface ISwimming
    {
        public void Swimming();
    }

    interface IWalk
    {
        public void IWalk();
    }

    #endregion

    #region 题目三
    abstract class StorageDevice
    {

        public StorageDevice(string name)
        {
            Name = name;
        }

        public string Name { get; set; }
    }

    interface IUSB
    {
        void ReadData();
    }

    class MP3 : IUSB
    {
        public MP3(string name)
        {
            Name = name;
        }
        public string Name { get; set; }

        public void ReadData()
        {
            Console.WriteLine("{0}在传输数据", this.Name);
        }
    }

    class USBDrive : StorageDevice, IUSB
    {
        public USBDrive() : base("USB")
        {
        }

        public void ReadData()
        {
            Console.WriteLine("{0}在传输数据",this.Name);
        }
    }

    class ExternalHardDrive : StorageDevice, IUSB
    {
        public ExternalHardDrive() : base("移动硬盘")
        {
        }

        public void ReadData()
        {
            Console.WriteLine("{0}在传输数据", this.Name);
        }
    }

    class Computer
    {
        public IUSB usb1;
    }
    #endregion
    internal class Program
    {
        static void Main(string[] args)
        {
            ExternalHardDrive hd = new ExternalHardDrive();
            USBDrive ub = new USBDrive();
            Computer c = new Computer();

            c.usb1 = hd;
            c.usb1.ReadData();
            
        }
    }
}
