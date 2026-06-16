using System.Windows;

namespace MESFramework.Shell;

public static class Program
{
    [STAThread]
    public static void Main()
    {
        var app = new App();
        app.Run();
    }
}
