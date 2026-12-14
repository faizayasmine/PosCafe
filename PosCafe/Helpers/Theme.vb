Imports System.Drawing
Imports System.Globalization

''' <summary>
''' Pusat warna & font aplikasi (tema coklat-emas). Semua halaman/form sebaiknya memakai
''' nilai dari sini, bukan Color.FromArgb(...) sendiri, supaya tampilan seragam dan mudah diubah.
''' </summary>
Public Module Theme

    ' ---------------- warna dasar ----------------
    Public ReadOnly Brown As Color = Color.FromArgb(43, 19, 11)
    Public ReadOnly BrownLight As Color = Color.FromArgb(68, 38, 26)
    Public ReadOnly Gold As Color = Color.FromArgb(184, 134, 56)
    Public ReadOnly GoldLight As Color = Color.FromArgb(214, 170, 96)
    Public ReadOnly GoldBright As Color = Color.FromArgb(240, 195, 70)

    ' ---------------- permukaan & garis ----------------
    Public ReadOnly PageBg As Color = Color.FromArgb(244, 244, 242)
    Public ReadOnly Surface As Color = Color.White
    Public ReadOnly PanelTint As Color = Color.FromArgb(248, 248, 246)
    Public ReadOnly FieldReadOnly As Color = Color.FromArgb(246, 246, 246)
    Public ReadOnly HoverCream As Color = Color.FromArgb(252, 247, 238)
    Public ReadOnly SelectionGold As Color = Color.FromArgb(248, 236, 212)
    Public ReadOnly PlaceholderBg As Color = Color.FromArgb(240, 236, 230)
    Public ReadOnly BorderGray As Color = Color.FromArgb(222, 222, 222)
    Public ReadOnly GridLine As Color = Color.FromArgb(236, 236, 236)
    Public ReadOnly ChartGrid As Color = Color.FromArgb(215, 215, 215)
    Public ReadOnly ChartBorder As Color = Color.FromArgb(190, 190, 190)

    ' ---------------- teks ----------------
    Public ReadOnly TextDark As Color = Color.FromArgb(33, 33, 33)
    Public ReadOnly TextMuted As Color = Color.FromArgb(120, 120, 120)
    Public ReadOnly SidebarText As Color = Color.FromArgb(235, 225, 215)
    Public ReadOnly SidebarMuted As Color = Color.FromArgb(150, 125, 110)

    ' ---------------- status & aksen ----------------
    Public ReadOnly ErrorRed As Color = Color.FromArgb(200, 50, 50)
    Public ReadOnly OkGreen As Color = Color.FromArgb(34, 150, 90)
    Public ReadOnly InfoBlue As Color = Color.FromArgb(40, 120, 220)
    Public ReadOnly WarnAmber As Color = Color.FromArgb(200, 130, 20)
    Public ReadOnly OkOnDark As Color = Color.FromArgb(120, 210, 150)
    Public ReadOnly ErrorOnDark As Color = Color.FromArgb(255, 140, 140)

    Public ReadOnly OkTint As Color = Color.FromArgb(232, 246, 238)
    Public ReadOnly InfoTint As Color = Color.FromArgb(232, 242, 253)
    Public ReadOnly WarnTint As Color = Color.FromArgb(254, 245, 226)
    Public ReadOnly ErrorTint As Color = Color.FromArgb(253, 233, 233)

    ' warna badge/status data (tabel, daftar pesanan)
    Public ReadOnly StatusGreen As Color = Color.FromArgb(76, 175, 80)
    Public ReadOnly StatusRed As Color = Color.FromArgb(229, 57, 53)
    Public ReadOnly StatusGray As Color = Color.FromArgb(158, 158, 158)
    Public ReadOnly StatusBlue As Color = Color.FromArgb(30, 136, 229)
    Public ReadOnly StatusOrange As Color = Color.FromArgb(239, 130, 20)
    Public ReadOnly BadgeBrown As Color = Color.FromArgb(120, 90, 70)

    ' warna kartu dashboard & tombol aksi utama
    Public ReadOnly AccentGreen As Color = Color.FromArgb(34, 170, 110)
    Public ReadOnly AccentPurple As Color = Color.FromArgb(140, 70, 170)

    ' ---------------- font (di-cache: satu objek per kombinasi, dipakai bersama) ----------------
    ' PENTING: jangan Dispose() font dari fungsi di bawah, dan jangan dibungkus Using.
    ' Untuk font sekali pakai (mis. menggambar bitmap) buat sendiri dengan New Font(...).
    Private ReadOnly _fonts As New Dictionary(Of String, Font)()
    Private ReadOnly _fontLock As New Object()

    Private Function CachedFont(family As String, size As Single, style As FontStyle) As Font
        Dim key As String = family & "|" & size.ToString(CultureInfo.InvariantCulture) & "|" & CInt(style).ToString(CultureInfo.InvariantCulture)
        SyncLock _fontLock
            Dim f As Font = Nothing
            If Not _fonts.TryGetValue(key, f) Then
                f = New Font(family, size, style, GraphicsUnit.Point)
                _fonts.Add(key, f)
            End If
            Return f
        End SyncLock
    End Function

    Public Function UiFont(size As Single, Optional style As FontStyle = FontStyle.Regular) As Font
        Return CachedFont("Segoe UI", size, style)
    End Function

    ''' <summary>Font ikon (karakter simbol monokrom): ikut warna teks, tidak berwarna-warni seperti emoji.</summary>
    Public Function IconFont(size As Single) As Font
        Return CachedFont("Segoe UI Symbol", size, FontStyle.Regular)
    End Function

    Public Function SymbolFont(size As Single, Optional style As FontStyle = FontStyle.Regular) As Font
        Return CachedFont("Segoe UI Symbol", size, style)
    End Function

End Module
