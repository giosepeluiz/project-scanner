// Instalador e desinstalador do Digitalizar para Windows, com o mesmo visual do programa (as peças vêm de src/).
// Uso:  Digitalizar-<v>-windows-setup.exe                          janela normal
//       ... /S [/D=pasta] [/semdesktop] [/seminiciar] [/abrir]     silencioso (código de saída 0 = certo)
//       Desinstalar.exe [/S] [/apagardados]                        desinstala
// Registro do que foi feito: %TEMP%\Digitalizar-instalador.log
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Digitalizar
{
    /// Erro com uma mensagem já pronta para o usuário
    class ErroInstalacao : Exception
    {
        public readonly int Codigo;
        public ErroInstalacao(string msg, int codigo) : base(msg) { Codigo = codigo; }
    }

    // ---------------------------------------------------------------- o trabalho em si (sem janela)
    static class Motor
    {
        public const string Nome = "Digitalizar", Exe = "Digitalizar.exe", Desinstalador = "Desinstalar.exe";
        public const string Site = "https://github.com/giosepeluiz/project-scanner";
        const string Chave = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Digitalizar";
        // só estes arquivos são gravados e só eles são apagados na desinstalação
        static readonly string[] Conteudo = { Exe, "LICENSE", "LICENCA-FONTE-UBUNTU.txt" };
        internal static string PastaDados = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Nome);
        internal static Action<string> FalharEm;        // usado só nos testes, para provocar uma falha no meio

        public static Version Versao { get { return Atualizador.VersaoAtual; } }
        public static string PastaPadrao { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", Nome); } }
        public static string ArquivoLog { get { return Path.Combine(Path.GetTempPath(), "Digitalizar-instalador.log"); } }

        public static void Log(string s)
        {
            try { File.AppendAllText(ArquivoLog, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + s + "\r\n"); } catch { }
        }

        static string Registro(string nome)
        {
            using (var k = Registry.CurrentUser.OpenSubKey(Chave)) return k == null ? null : k.GetValue(nome) as string;
        }

        /// Pasta da instalação existente, ou null
        public static string PastaInstalada
        {
            get { string p = Registro("InstallLocation"); return p != null && File.Exists(Path.Combine(p, Exe)) ? p : null; }
        }

        public static Version VersaoInstalada
        {
            get { Version v; return PastaInstalada != null && Version.TryParse(Registro("DisplayVersion"), out v) ? v : null; }
        }

        /// Exige caminho completo; em pasta com outros arquivos, ou na raiz do disco, usa uma subpasta própria
        public static string Destino(string escrito)
        {
            string p = (escrito ?? "").Trim().Trim('"');
            bool completo;
            try { completo = p.Length > 2 && (p[1] == ':' && p[2] == '\\' || p.StartsWith(@"\\")) && Path.GetFullPath(p).Length > 0; }
            catch { completo = false; }
            if (!completo) throw new ErroInstalacao(L.T("Escreva o caminho completo da pasta."), 4);
            p = Path.GetFullPath(p);
            if (Path.GetPathRoot(p) == p) return Path.Combine(p, Nome);
            p = p.TrimEnd('\\');
            bool nossa = File.Exists(Path.Combine(p, Exe)) && File.Exists(Path.Combine(p, Desinstalador));
            return Directory.Exists(p) && !nossa && Directory.EnumerateFileSystemEntries(p).Any() ? Path.Combine(p, Nome) : p;
        }

        /// O programa instalado nesta pasta está aberto?
        static bool Aberto(string pasta)
        {
            string exe = Path.Combine(pasta, Exe);
            if (!File.Exists(exe)) return false;
            try { using (new FileStream(exe, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) return false; }
            catch (UnauthorizedAccessException) { return true; }
            catch (IOException) { return true; }
        }

        static void EsperarFechar(string pasta, int segundos)
        {
            for (int i = 0; Aberto(pasta); i++)
            {
                if (i >= segundos * 4) throw new ErroInstalacao(L.T("O Digitalizar está aberto. Salve o seu trabalho, feche o programa e tente de novo."), 2);
                Thread.Sleep(250);
            }
        }

        static byte[] Recurso(string nome)
        {
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(nome))
            using (var m = new MemoryStream()) { if (s == null) return null; s.CopyTo(m); return m.ToArray(); }
        }

        public static string Texto(string recurso) { var b = Recurso(recurso); return b == null ? "" : System.Text.Encoding.UTF8.GetString(b); }

        public static string Instalar(string escrito, bool desktop, bool iniciar, bool silencioso, Action<int, string> passo)
        {
            passo(5, L.T("Preparando…"));
            string pasta = Destino(escrito);
            Log("instalar " + Versao + " em " + pasta);
            EsperarFechar(pasta, silencioso ? 30 : 2);

            byte[] pacote = Recurso("pacote.zip");
            string soma;
            using (var sha = SHA256.Create()) soma = pacote == null ? "" : BitConverter.ToString(sha.ComputeHash(pacote)).Replace("-", "").ToLowerInvariant();
            if (soma.Length == 0 || soma != Texto("pacote.sha256").Trim()) throw new ErroInstalacao(L.T("O arquivo do instalador está danificado. Baixe-o de novo."), 5);
            passo(20, L.T("Preparando…"));

            bool pastaNova = !Directory.Exists(pasta);
            Directory.CreateDirectory(pasta);
            string marca = Process.GetCurrentProcess().Id.ToString(), novo = Path.Combine(pasta, ".novo-" + marca), antigo = Path.Combine(pasta, ".antigo-" + marca);
            var trocados = new List<string>();
            try
            {
                Directory.CreateDirectory(novo); Directory.CreateDirectory(antigo);
                using (var z = new ZipArchive(new MemoryStream(pacote)))
                    for (int i = 0; i < Conteudo.Length; i++)
                    {
                        var ent = z.GetEntry(Conteudo[i]);
                        if (ent == null) throw new ErroInstalacao(L.T("O arquivo do instalador está danificado. Baixe-o de novo."), 5);
                        ent.ExtractToFile(Path.Combine(novo, Conteudo[i]));
                        passo(25 + 35 * (i + 1) / Conteudo.Length, L.T("Copiando os arquivos…"));
                    }
                File.Copy(Assembly.GetExecutingAssembly().Location, Path.Combine(novo, Desinstalador));

                foreach (string f in Conteudo.Concat(new[] { Desinstalador }))
                {
                    string final = Path.Combine(pasta, f);
                    if (File.Exists(final)) File.Move(final, Path.Combine(antigo, f));
                    trocados.Add(f);
                    File.Move(Path.Combine(novo, f), final);
                    if (FalharEm != null) FalharEm(f);
                }
                passo(80, L.T("Criando os atalhos…"));
                if (iniciar) Atalho(Environment.SpecialFolder.Programs, pasta); else ApagarAtalho(Environment.SpecialFolder.Programs);
                if (desktop) Atalho(Environment.SpecialFolder.DesktopDirectory, pasta); else ApagarAtalho(Environment.SpecialFolder.DesktopDirectory);
                Registrar(pasta);
            }
            catch (Exception e)
            {
                Log("falhou, voltando ao que era: " + e);
                foreach (string f in trocados)      // volta ao estado anterior
                {
                    string final = Path.Combine(pasta, f), copia = Path.Combine(antigo, f);
                    try { File.Delete(final); if (File.Exists(copia)) File.Move(copia, final); } catch (Exception x) { Log("reversão: " + x.Message); }
                }
                ApagarPasta(novo); ApagarPasta(antigo);
                if (pastaNova) { ApagarAtalho(Environment.SpecialFolder.Programs); ApagarAtalho(Environment.SpecialFolder.DesktopDirectory); try { Directory.Delete(pasta); } catch { } }
                throw;
            }
            ApagarPasta(novo); ApagarPasta(antigo);
            try { File.Delete(Path.Combine(pasta, Exe + ".antiga")); } catch { }
            passo(100, L.T("Instalação concluída"));
            Log("concluído");
            return Path.Combine(pasta, Exe);
        }

        /// Pasta de trabalho criada pelo próprio instalador (só tem arquivos soltos)
        static void ApagarPasta(string p)
        {
            try { foreach (var f in Directory.GetFiles(p)) File.Delete(f); Directory.Delete(p); } catch { }
        }

        static void Registrar(string pasta)
        {
            using (var k = Registry.CurrentUser.CreateSubKey(Chave))
            {
                string des = "\"" + Path.Combine(pasta, Desinstalador) + "\"";
                k.SetValue("DisplayName", Nome);
                k.SetValue("DisplayVersion", Versao.ToString());
                k.SetValue("Publisher", Sobre.Autor);
                k.SetValue("DisplayIcon", Path.Combine(pasta, Exe));
                k.SetValue("InstallLocation", pasta);
                k.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"));
                k.SetValue("URLInfoAbout", Site);
                k.SetValue("URLUpdateInfo", Site + "/releases");
                k.SetValue("Comments", "Licença MIT");
                k.SetValue("UninstallString", des);
                k.SetValue("QuietUninstallString", des + " /S");
                k.SetValue("NoModify", 1); k.SetValue("NoRepair", 1);
                k.SetValue("EstimatedSize", (int)(Conteudo.Concat(new[] { Desinstalador }).Sum(f => new FileInfo(Path.Combine(pasta, f)).Length) / 1024));
            }
        }

        static string CaminhoAtalho(Environment.SpecialFolder onde) { return Path.Combine(Environment.GetFolderPath(onde), Nome + ".lnk"); }
        static void ApagarAtalho(Environment.SpecialFolder onde) { try { File.Delete(CaminhoAtalho(onde)); } catch { } }

        static void Atalho(Environment.SpecialFolder onde, string pasta)
        {
            var tipo = Type.GetTypeFromProgID("WScript.Shell");
            dynamic shell = Activator.CreateInstance(tipo);
            try
            {
                dynamic a = shell.CreateShortcut(CaminhoAtalho(onde));
                a.TargetPath = Path.Combine(pasta, Exe);
                a.WorkingDirectory = pasta;
                a.Description = Nome;
                a.Save();
                Marshal.FinalReleaseComObject(a);
            }
            finally { Marshal.FinalReleaseComObject(shell); }
            Identificar(CaminhoAtalho(onde));
        }

        [StructLayout(LayoutKind.Sequential, Pack = 4)] struct ChavePropriedade { public Guid Formato; public uint Id; }
        [StructLayout(LayoutKind.Sequential)] struct Valor { public ushort Tipo, R1, R2, R3; public IntPtr Texto, Resto; }
        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99")]
        interface IPropertyStore { void GetCount(out uint n); void GetAt(uint i, out ChavePropriedade c); void GetValue(ref ChavePropriedade c, out Valor v); void SetValue(ref ChavePropriedade c, ref Valor v); void Commit(); }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
        static extern void SHGetPropertyStoreFromParsingName(string caminho, IntPtr bind, int modo, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IPropertyStore loja);

        /// Grava no atalho a identificação do programa (AppUserModelID): sem ela, o Windows não deixa oferecer "Fixar na barra de tarefas"
        static void Identificar(string atalho)
        {
            IntPtr texto = IntPtr.Zero;
            try
            {
                var iid = typeof(IPropertyStore).GUID;
                IPropertyStore loja;
                SHGetPropertyStoreFromParsingName(atalho, IntPtr.Zero, 2, ref iid, out loja);       // 2 = leitura e escrita
                texto = Marshal.StringToCoTaskMemUni(BarraDeTarefas.Id);
                var c = new ChavePropriedade { Formato = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), Id = 5 };
                var v = new Valor { Tipo = 31, Texto = texto };      // 31 = VT_LPWSTR
                loja.SetValue(ref c, ref v);
                loja.Commit();
                Marshal.FinalReleaseComObject(loja);
            }
            catch (Exception e) { Log("identificação do atalho: " + e.Message); }        // o atalho funciona sem ela
            finally { Marshal.FreeCoTaskMem(texto); }
        }

        public static void Desinstalar(string pasta, bool apagarDados, bool silencioso, Action<int, string> passo)
        {
            Log("desinstalar de " + pasta + (apagarDados ? " com as configurações" : ""));
            passo(10, L.T("Removendo…"));
            EsperarFechar(pasta, silencioso ? 30 : 2);
            // apaga só o que foi instalado; a pasta só sai se ficar vazia
            foreach (string f in Conteudo.Concat(new[] { Desinstalador, Exe + ".antiga", "erro.log" }))
                for (int i = 0; ; i++)
                    try { File.Delete(Path.Combine(pasta, f)); break; }
                    catch (Exception) { if (i >= 20) throw; Thread.Sleep(150); }       // o desinstalador original ainda pode estar fechando
            try { Directory.Delete(pasta); } catch { }
            passo(60, L.T("Removendo…"));
            ApagarAtalho(Environment.SpecialFolder.Programs);
            ApagarAtalho(Environment.SpecialFolder.DesktopDirectory);
            Registry.CurrentUser.DeleteSubKeyTree(Chave, false);
            if (apagarDados)
            {
                try { File.Delete(Path.Combine(PastaDados, "config.ini")); Directory.Delete(PastaDados); } catch { }
            }
            passo(100, L.T("Digitalizar desinstalado"));
            Log("desinstalado");
        }
    }

    static class Instalador
    {
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

        static bool Tem(string[] a, string op) { return a.Any(x => x.Equals(op, StringComparison.OrdinalIgnoreCase)); }

        [STAThread]
        static int Main(string[] args)
        {
            try { SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Preparar();
            bool silencioso = Tem(args, "/S") || Tem(args, "--silent");
            string pasta = args.Where(x => x.StartsWith("/D=", StringComparison.OrdinalIgnoreCase)).Select(x => x.Substring(3)).FirstOrDefault();
            string eu = Assembly.GetExecutingAssembly().Location;
            bool remover = Path.GetFileName(eu).Equals(Motor.Desinstalador, StringComparison.OrdinalIgnoreCase) || Tem(args, "/desinstalar");
            try
            {
                if (remover)
                {
                    if (!Tem(args, "/desinstalar"))     // um programa aberto não pode se apagar: continua a partir de uma cópia temporária
                    {
                        string copia = Path.Combine(Path.GetTempPath(), "Digitalizar-desinstalar-" + Process.GetCurrentProcess().Id + ".exe");
                        File.Copy(eu, copia, true);
                        var p = Process.Start(new ProcessStartInfo(copia, "/desinstalar " + (silencioso ? "/S " : "") + (Tem(args, "/apagardados") ? "/apagardados " : "") + "\"/D=" + Path.GetDirectoryName(eu) + "\"") { UseShellExecute = false });
                        return p == null ? 1 : 0;
                    }
                    if (pasta == null) pasta = Motor.PastaInstalada;
                    if (pasta == null || !File.Exists(Path.Combine(pasta, Motor.Desinstalador))) return 4;
                    if (silencioso) Motor.Desinstalar(pasta, Tem(args, "/apagardados"), true, (n, t) => { });
                    else Application.Run(new JanelaInstalador(true, pasta));
                    ApagarCopia(eu);
                    return 0;
                }
                if (silencioso)
                {
                    var atual = Motor.VersaoInstalada;
                    if (atual != null && atual > Motor.Versao) { Motor.Log("já há uma versão mais nova: " + atual); return 3; }
                    bool existia = atual != null;       // numa atualização, os atalhos ficam como o usuário deixou
                    string exe = Motor.Instalar(pasta ?? Motor.PastaInstalada ?? Motor.PastaPadrao,
                        existia ? TemAtalho(Environment.SpecialFolder.DesktopDirectory) : !Tem(args, "/semdesktop"),
                        existia ? TemAtalho(Environment.SpecialFolder.Programs) : !Tem(args, "/seminiciar"), true, (n, t) => { });
                    if (Tem(args, "/abrir")) Process.Start(exe);
                    return 0;
                }
                Application.Run(new JanelaInstalador(false, pasta));
                return 0;
            }
            catch (Exception e)
            {
                Motor.Log("erro: " + e);
                // a atualização falhou, mas a versão anterior continua lá: reabre
                if (silencioso && !remover && Tem(args, "/abrir") && Motor.PastaInstalada != null) try { Process.Start(Path.Combine(Motor.PastaInstalada, Motor.Exe)); } catch { }
                if (!silencioso) MessageBox.Show(e.Message, Motor.Nome, MessageBoxButtons.OK, MessageBoxIcon.Error);
                var ei = e as ErroInstalacao;
                return ei != null ? ei.Codigo : 1;
            }
        }

        public static bool TemAtalho(Environment.SpecialFolder onde) { return File.Exists(Path.Combine(Environment.GetFolderPath(onde), Motor.Nome + ".lnk")); }

        /// Tema e idioma: os que o usuário já usa no programa; na primeira vez, os do sistema
        internal static void Preparar()
        {
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) Tema.Escala = g.DpiX / 96f;
            Tema.Carregar();
            if (Prefs.Obter("tema", "") == "") Tema.ModoTema = "sistema";
            Tema.Estilo = "digitalizar";
            if (Tema.Destaque == "tema") Tema.Destaque = "azul";
            Tema.Reaplicar();
            L.Iniciar();
        }

        static void ApagarCopia(string eu)
        {
            if (!Path.GetFileName(eu).StartsWith("Digitalizar-desinstalar-")) return;
            try { Process.Start(new ProcessStartInfo("cmd.exe", "/c ping -n 3 127.0.0.1 >nul & del /f /q \"" + eu + "\"") { UseShellExecute = false, CreateNoWindow = true }); } catch { }
        }
    }
}
