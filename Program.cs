using System;
using System.Windows.Forms;

namespace Brightness 
{

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new BrightnessForm());
    }
}