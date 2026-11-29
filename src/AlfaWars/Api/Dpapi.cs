using System.Runtime.InteropServices;

namespace AlfaWars.Api;

/// <summary>
/// Cifrado con la cuenta de Windows del usuario (DPAPI), llamando directamente a Windows (crypt32.dll), sin librerías:
/// lo mismo que hacía el paquete ProtectedData, y compatible con lo ya guardado.
/// </summary>
internal static class Dpapi
{
    [StructLayout(LayoutKind.Sequential)]
    private struct Blob { public int Largo; public IntPtr Datos; }

    private const int SinVentanas = 0x1;   // CRYPTPROTECT_UI_FORBIDDEN, como ProtectedData

    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CryptProtectData(ref Blob entrada, string? descripcion, IntPtr entropia, IntPtr reservado, IntPtr aviso, int flags, ref Blob salida);

    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CryptUnprotectData(ref Blob entrada, IntPtr descripcion, IntPtr entropia, IntPtr reservado, IntPtr aviso, int flags, ref Blob salida);

    [DllImport("kernel32.dll")]
    private static extern IntPtr LocalFree(IntPtr p);

    public static byte[] Cifrar(byte[] datos) => Llamar(datos, true);
    public static byte[] Descifrar(byte[] datos) => Llamar(datos, false);

    private static byte[] Llamar(byte[] datos, bool cifrar)
    {
        var entrada = new Blob { Largo = datos.Length, Datos = Marshal.AllocHGlobal(Math.Max(1, datos.Length)) };
        var salida = new Blob();
        try
        {
            Marshal.Copy(datos, 0, entrada.Datos, datos.Length);
            bool ok = cifrar
                ? CryptProtectData(ref entrada, "", IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, SinVentanas, ref salida)
                : CryptUnprotectData(ref entrada, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, SinVentanas, ref salida);
            if (!ok) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            var r = new byte[salida.Largo];
            Marshal.Copy(salida.Datos, r, 0, salida.Largo);
            return r;
        }
        finally
        {
            Marshal.FreeHGlobal(entrada.Datos);
            if (salida.Datos != IntPtr.Zero) LocalFree(salida.Datos);
        }
    }
}
