// Pede ao Windows para fixar o programa na barra de tarefas. A API do Windows é usada por reflexão, sem referências extras.
// Regras da Microsoft: o pedido parte do programa (nunca do instalador), com a janela na frente, depois de um clique, e o
// programa precisa ter atalho no menu Iniciar com a mesma identificação do processo (sem ela, o Windows não libera).
// O Windows mostra a própria pergunta; quem decide é o usuário.
using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace Digitalizar
{
    static class BarraDeTarefas
    {
        // só existe nos Windows em que programas de fora da loja podem fazer o pedido
        [ComImport, Guid("CDFEFD63-E879-4134-B9A7-8283F05F9480"), InterfaceType(ComInterfaceType.InterfaceIsIInspectable)]
        interface ITaskbarManagerDesktopAppSupportStatics { }

        /// Identificação no Windows; o instalador grava a mesma nos atalhos
        public const string Id = "GiosepeLuiz.Digitalizar";

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SetCurrentProcessExplicitAppUserModelID(string id);

        /// Antes de criar janelas. Só na versão instalada: um portátil fixado à mão continua com o mesmo ícone
        public static void Identificar() { if (Config.Windows && Atualizador.Instalado) try { SetCurrentProcessExplicitAppUserModelID(Id); } catch (Exception) { } }

        static object Gerente()
        {
            var t = Type.GetType("Windows.UI.Shell.TaskbarManager, Windows.UI, ContentType=WindowsRuntime");
            if (t == null || !(WindowsRuntimeMarshal.GetActivationFactory(t) is ITaskbarManagerDesktopAppSupportStatics)) return null;
            return t.GetMethod("GetDefault").Invoke(null, null);
        }

        static bool Prop(object g, string nome) { return (bool)g.GetType().GetProperty(nome).GetValue(g, null); }

        static Task<bool> Chamar(object g, string metodo)
        {
            object op = g.GetType().GetMethod(metodo).Invoke(g, null);
            var ext = Type.GetType("System.WindowsRuntimeSystemExtensions, System.Runtime.WindowsRuntime, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089");
            var m = ext.GetMethods().First(x => x.Name == "AsTask" && x.GetParameters().Length == 1 && x.GetParameters()[0].ParameterType.Name == "IAsyncOperation`1");
            return (Task<bool>)m.MakeGenericMethod(typeof(bool)).Invoke(null, new[] { op });
        }

        /// Até a atualização KB5074105, o Windows 11 podia exigir uma liberação da Microsoft para isto
        static bool PrecisaDeLiberacao()
        {
            using (var hk = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
            using (var k = hk.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\AppModel\LimitedAccessFeatures\com.microsoft.windows.taskbar.pin"))
            {
                object v = k == null ? null : k.GetValue("4096B239A7295B635C090E647E867B5707DA6AB6CB78340B01FE4E0C8F4953D4");
                return v is int && (int)v != 0;
            }
        }

        /// O resultado volta na thread da janela; null = o Windows não respondeu
        static void Depois(Task<bool> t, Action<bool?> fim)
        {
            t.ContinueWith(x => { bool ok = x.Exception == null && !x.IsCanceled; fim(ok ? x.Result : (bool?)null); }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        /// Chama "sim" se vale a pena oferecer: o Windows permite e o programa ainda não está fixado
        public static void SePuder(Action sim)
        {
            if (!Config.Windows) return;
            try
            {
                object g = Gerente();
                if (g == null || PrecisaDeLiberacao() || !Prop(g, "IsSupported") || !Prop(g, "IsPinningAllowed")) return;
                Depois(Chamar(g, "IsCurrentAppPinnedAsync"), fixado => { if (fixado == false) sim(); });
            }
            catch (Exception) { }       // Windows antigo ou sem suporte: não oferece
        }

        /// Chame no clique do botão, com a janela na frente. "fim" recebe a resposta do usuário, ou null se o pedido falhou
        public static void Pedir(Action<bool?> fim)
        {
            try { Depois(Chamar(Gerente(), "RequestPinCurrentAppAsync"), fim); }
            catch (Exception) { fim(null); }
        }
    }
}
