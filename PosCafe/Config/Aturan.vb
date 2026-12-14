''' <summary>
''' Aturan & angka tetap aplikasi di satu tempat. Ubah di sini, berlaku di semua halaman.
''' </summary>
Public Module Aturan

    ''' <summary>Jumlah baris per halaman pada tabel data.</summary>
    Public Const BarisPerHalaman As Integer = 25

    ''' <summary>Lebar struk dalam karakter (font monospace). Printer thermal 58 mm kira-kira 32, 80 mm kira-kira 40-48.</summary>
    Public Const LebarStrukKarakter As Integer = 40

    ''' <summary>Panjang minimal password user.</summary>
    Public Const PasswordMinimal As Integer = 6

    ''' <summary>Panjang username (huruf kecil, angka, titik, strip, underscore).</summary>
    Public Const UsernameMin As Integer = 3
    Public Const UsernameMax As Integer = 30

    ''' <summary>File log error di folder logs\ dihapus otomatis setelah sekian hari.</summary>
    Public Const LogSimpanHari As Integer = 30

End Module
