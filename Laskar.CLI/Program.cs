using System.Text.Json;
using System.Text;
using System.Net.Http;
using Laskar.Shared.Models;
using Laskar.CLI.Services;

class Program
{
    static HttpClient client = new HttpClient();
    static UserRole? role = null;

    static async Task Main(string[] args)
    {
        try
        {
            Console.OutputEncoding = Encoding.UTF8;
            client.BaseAddress = new Uri("http://localhost:5077/");

            await LoginLoop();
            if (role != null)
                await MenuLoop();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Terjadi kesalahan fatal: {ex.Message}");
            Console.WriteLine("Tekan Enter untuk keluar...");
            Console.ReadLine();
        }
    }

    static async Task LoginLoop()
    {
        while (true)
        {
            Console.Clear();
            Console.WriteLine("===== LASKAR LOGIN =====");
            Console.Write("Username: ");
            string username = Console.ReadLine()?.Trim() ?? "";
            Console.Write("Password: ");
            string password = Console.ReadLine()?.Trim() ?? "";

            var loginData = new { Username = username, Password = password };
            var content = new StringContent(JsonSerializer.Serialize(loginData), Encoding.UTF8, "application/json");

            try
            {
                var response = await client.PostAsync("api/login", content);

                if (response.IsSuccessStatusCode)
                {
                    var resultJson = await response.Content.ReadAsStringAsync();
                    var result = JsonSerializer.Deserialize<LoginResponse>(resultJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                    string state = result?.State?.Trim().ToLower() ?? "";

                    if (state.Contains("admin"))
                        role = UserRole.Admin;
                    else if (state.Contains("guru"))
                        role = UserRole.Guru;
                    else
                    {
                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.WriteLine($"❌ Role tidak dikenali dari state: '{result?.State}'");
                        Console.ResetColor();
                        await Task.Delay(1500);
                        continue;
                    }


                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine($"✅ {result?.Message} (Role: {role})");
                    Console.ResetColor();
                    await Task.Delay(1500);
                    break;
                }
                else
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine("❌ Login gagal. Username/password salah.");
                    Console.ResetColor();
                    await Task.Delay(1500);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error saat login: {ex.Message}");
                await Task.Delay(2000);
            }
        }
    }

    static async Task MenuLoop()
    {
        while (true)
        {
            Console.Clear();
            Console.WriteLine("===== MENU UTAMA =====");
            Console.WriteLine($"Role Anda: {role}");
            Console.WriteLine("--------------------------");

            if (role == UserRole.Admin)
            {
                Console.WriteLine("1. Lihat Akun Guru");
                Console.WriteLine("2. Tambah Akun Guru");
                Console.WriteLine("3. Logout");
                Console.Write("Pilih menu: ");
                var input = Console.ReadLine();

                switch (input)
                {
                    case "1": await LihatGuru(); break;
                    case "2": await TambahGuru(); break;
                    case "3": await Logout(); return;
                    default: Console.WriteLine("❌ Menu tidak valid"); break;
                }
            }
            else if (role == UserRole.Guru)
            {
                Console.WriteLine("1. Input Perkembangan");
                Console.WriteLine("2. Lihat Data Perkembangan");
                Console.WriteLine("3. Cetak PDF");
                Console.WriteLine("4. Logout");
                Console.Write("Pilih menu: ");
                var input = Console.ReadLine();

                switch (input)
                {
                    case "1": await InputPerkembangan(); break;
                    case "2": await LihatPerkembangan(); break;
                    case "3": await CetakPdf(); break;
                    case "4": await Logout(); return;
                    default: Console.WriteLine("❌ Menu tidak valid"); break;
                }
            }

            Console.WriteLine("\nTekan Enter untuk kembali ke menu...");
            Console.ReadLine();
        }
    }

    static async Task Logout()
    {
        await client.PostAsync("api/login/logout", null);

        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("✅ Logout berhasil.");
        Console.ResetColor();
        Console.WriteLine("Tekan Enter untuk keluar...");
        Console.ReadLine();
    }

    static async Task LihatGuru()
    {
        var res = await client.GetAsync("api/guru");
        var data = await res.Content.ReadAsStringAsync();
        Console.WriteLine("\n📋 Daftar Akun Guru:");
        Console.WriteLine(data);
    }

    static async Task TambahGuru()
    {
        Console.Write("Nama: "); string nama = Console.ReadLine() ?? "";
        Console.Write("Username: "); string user = Console.ReadLine() ?? "";
        Console.Write("Password: "); string pass = Console.ReadLine() ?? "";

        var guru = new { Nama = nama, Username = user, Password = pass };
        var content = new StringContent(JsonSerializer.Serialize(guru), Encoding.UTF8, "application/json");
        var res = await client.PostAsync("api/guru", content);

        Console.WriteLine(await res.Content.ReadAsStringAsync());
    }

    static async Task InputPerkembangan()
    {
        var dto = new InputPerkembanganDto();
        Console.Write("Nama Siswa: "); dto.NamaSiswa = Console.ReadLine() ?? "";
        Console.Write("Nomor Induk: "); dto.NomorInduk = Console.ReadLine() ?? "";
        Console.Write("Kelas: "); dto.Kelas = Console.ReadLine() ?? "";
        Console.Write("Semester: "); dto.Semester = int.Parse(Console.ReadLine() ?? "1");
        Console.Write("Tahun Ajaran: "); dto.TahunAjaran = int.Parse(Console.ReadLine() ?? "2024");

        Console.Write("Catatan Agama: "); dto.Kategori.NilaiAgama = Console.ReadLine() ?? "";
        Console.Write("Catatan Jati Diri: "); dto.Kategori.JatiDiri = Console.ReadLine() ?? "";
        Console.Write("Catatan Literasi & STEM: "); dto.Kategori.LiterasiDanSTEM = Console.ReadLine() ?? "";
        Console.Write("Catatan P5: "); dto.Kategori.ProyekPenguatanPancasila = Console.ReadLine() ?? "";

        var content = new StringContent(JsonSerializer.Serialize(dto), Encoding.UTF8, "application/json");
        var res = await client.PostAsync("api/perkembangan", content);
        Console.WriteLine(await res.Content.ReadAsStringAsync());
    }

    static async Task LihatPerkembangan()
    {
        var res = await client.GetAsync("api/perkembangan");
        var data = await res.Content.ReadAsStringAsync();
        Console.WriteLine("\n📊 Data Perkembangan:");
        Console.WriteLine(data);
    }

    static async Task CetakPdf()
    {
        Console.Write("ID Perkembangan: ");
        if (int.TryParse(Console.ReadLine(), out int id))
        {
            var res = await client.GetAsync($"api/perkembangan/{id}");
            if (!res.IsSuccessStatusCode)
            {
                Console.WriteLine("❌ Data tidak ditemukan.");
                return;
            }

            var json = await res.Content.ReadAsStringAsync();
            var data = JsonSerializer.Deserialize<PerkembanganSiswa>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            string path = $"Laporan_{data!.NamaSiswa.Replace(" ", "_")}.pdf";
            if (PdfGenerator.GenerateReport(data, path))
                Console.WriteLine($"✅ PDF disimpan di {path}");
            else
                Console.WriteLine("❌ Gagal mencetak PDF");
        }
    }
}
