using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Threading;
using System.Windows.Forms;

namespace AudioToggleTray;

internal sealed class Updater : IDisposable
{
    const string BaseUrl = "https://github.com/benjaminsuarez002-design/AudioToggleTray/releases/latest/download/";
    readonly System.Threading.Timer timer;
    readonly Control dispatcher = new Control();
    readonly ApplicationContext tray;
    int busy;
    public Updater(ApplicationContext context)
    {
        tray = context;
        _ = dispatcher.Handle;
        timer = new System.Threading.Timer(Check, null, 15000, 6*60*60*1000);
    }
    public static bool WaitForPrevious(string[] args)
    {
        if (args.Length != 2 || args[0] != "--updated" || !int.TryParse(args[1], out int pid)) return true;
        try { using(var old = Process.GetProcessById(pid)) return old.WaitForExit(30000); }
        catch(ArgumentException) { return true; }
    }
    void Check(object state)
    {
        if(Interlocked.Exchange(ref busy,1)!=0) return;
        try
        {
            using(var web = new WebClient())
            using(var rsa = new RSACryptoServiceProvider())
            using(var reader = new StreamReader(typeof(Updater).Assembly.GetManifestResourceStream("public.xml")))
            using(var sha = SHA256.Create())
            {
                web.Headers["User-Agent"]="AudioToggleTray";
                rsa.PersistKeyInCsp=false;
                rsa.FromXmlString(reader.ReadToEnd());
                var manifest=web.DownloadData(BaseUrl+"version.txt");
                var signature=web.DownloadData(BaseUrl+"version.sig");
                if(!rsa.VerifyData(manifest,"SHA256",signature)) throw new InvalidDataException("Firma inválida");
                var parts=System.Text.Encoding.ASCII.GetString(manifest).Trim().Split(' ');
                var version=Version.Parse(parts[0]);
                if(version<=typeof(Updater).Assembly.GetName().Version) return;
                var bytes=web.DownloadData(BaseUrl+"AudioToggleTray.exe");
                if(Convert.ToBase64String(sha.ComputeHash(bytes))!=parts[1]) throw new InvalidDataException("Hash inválido");
                dispatcher.Invoke((MethodInvoker)(()=>Install(bytes)));
            }
        }
        catch(Exception ex){ AppLog.Write("Actualización: "+ex.Message); }
        finally { Interlocked.Exchange(ref busy,0); }
    }
    void Install(byte[] bytes)
    {
        string path=Application.ExecutablePath, backup=path+".previous", temp=path+".new";
        using(var stream=new FileStream(temp,FileMode.Create,FileAccess.Write,FileShare.None))
        { stream.Write(bytes,0,bytes.Length); stream.Flush(true); }
        File.Delete(backup);
        File.Move(path,backup);
        try
        {
            File.Move(temp,path);
            Process.Start(new ProcessStartInfo(path,"--updated "+Process.GetCurrentProcess().Id)
                {UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(path)});
        }
        catch
        {
            File.Delete(path);
            File.Move(backup,path);
            throw;
        }
        tray.ExitThread();
    }
    public void Dispose(){timer.Dispose(); dispatcher.Dispose();}
}
