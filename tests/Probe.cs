using System;
using System.IO;
using System.Text;
public static class Probe {
 [STAThread] public static void Main(string[] args) {File.WriteAllLines(args[0],new[]{Environment.CurrentDirectory,args[1],args[2]},Encoding.UTF8);}
}
