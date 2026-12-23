using System.Buffers.Binary;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

if (args.Length is < 1 or > 2 || args[0] is not ("backup" or "restore-test"))
{
    Console.Error.WriteLine("Usage: DayPay.Backup backup | restore-test <encrypted-file>");
    return 2;
}

var keyText = Environment.GetEnvironmentVariable("DAYPAY_BACKUP_KEY");
if (string.IsNullOrWhiteSpace(keyText))
{
    Console.Error.WriteLine("DAYPAY_BACKUP_KEY is required (base64, 32 bytes).");
    return 2;
}
byte[] key;
try { key = Convert.FromBase64String(keyText); }
catch (FormatException) { Console.Error.WriteLine("Invalid backup key."); return 2; }
if (key.Length != 32)
{
    Console.Error.WriteLine("Backup key must decode to 32 bytes.");
    return 2;
}
var directory = Environment.GetEnvironmentVariable("DAYPAY_BACKUP_DIRECTORY");
if (string.IsNullOrWhiteSpace(directory))
{
    Console.Error.WriteLine("DAYPAY_BACKUP_DIRECTORY is required.");
    return 2;
}
Directory.CreateDirectory(directory);
const int chunkSize = 1024 * 1024;
var header = Encoding.ASCII.GetBytes("DAYPAYB1");

if (args[0] == "backup")
{
    var file = Path.Combine(directory, DateTimeOffset.UtcNow.ToString("yyyyMMddTHHmmssZ") + ".dpb");
    var partial = file + ".partial";
    try
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo("pg_dump")
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            }
        };
        process.StartInfo.ArgumentList.Add("-Fc");
        process.StartInfo.ArgumentList.Add("--no-owner");
        process.StartInfo.ArgumentList.Add("--no-acl");
        process.Start();
        var errors = process.StandardError.ReadToEndAsync();
        await using (var output = new FileStream(partial, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            await output.WriteAsync(header);
            using var aes = new AesGcm(key, 16);
            var buffer = new byte[chunkSize];
            while (true)
            {
                var count = await process.StandardOutput.BaseStream.ReadAsync(buffer);
                if (count == 0) break;
                var nonce = RandomNumberGenerator.GetBytes(12);
                var tag = new byte[16];
                var ciphertext = new byte[count];
                aes.Encrypt(nonce, buffer.AsSpan(0, count), ciphertext, tag);
                var length = new byte[4];
                BinaryPrimitives.WriteInt32LittleEndian(length, count);
                await output.WriteAsync(length);
                await output.WriteAsync(nonce);
                await output.WriteAsync(tag);
                await output.WriteAsync(ciphertext);
            }
            await output.FlushAsync();
        }
        await process.WaitForExitAsync();
        var errorText = await errors;
        if (process.ExitCode != 0)
            throw new InvalidOperationException("pg_dump failed: " + errorText[..Math.Min(300, errorText.Length)]);
        File.Move(partial, file);
        var backups = Directory.GetFiles(directory, "*.dpb").OrderByDescending(Path.GetFileName).ToList();
        foreach (var old in backups.Skip(14)) File.Delete(old);
        Console.WriteLine($"Encrypted backup created: {Path.GetFileName(file)}");
        return 0;
    }
    catch (Exception ex)
    {
        if (File.Exists(partial)) File.Delete(partial);
        Console.Error.WriteLine("Backup failed: " + ex.Message);
        return 1;
    }
}

if (args.Length != 2)
{
    Console.Error.WriteLine("restore-test requires an encrypted file.");
    return 2;
}
var testDb = Environment.GetEnvironmentVariable("DAYPAY_RESTORE_TEST_DB");
var sourceDb = Environment.GetEnvironmentVariable("PGDATABASE");
if (string.IsNullOrWhiteSpace(testDb) || !testDb.EndsWith("_restore_test", StringComparison.OrdinalIgnoreCase) ||
    string.Equals(testDb, sourceDb, StringComparison.OrdinalIgnoreCase))
{
    Console.Error.WriteLine("DAYPAY_RESTORE_TEST_DB must name a separate *_restore_test database.");
    return 2;
}
try
{
    var file = Path.GetFullPath(args[1]);
    await using var input = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read);
    var foundHeader = new byte[header.Length];
    await input.ReadExactlyAsync(foundHeader);
    if (!foundHeader.SequenceEqual(header)) throw new InvalidDataException("Invalid backup header.");
    using var process = new Process
    {
        StartInfo = new ProcessStartInfo("pg_restore")
        {
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardError = true
        }
    };
    process.StartInfo.ArgumentList.Add("--clean");
    process.StartInfo.ArgumentList.Add("--if-exists");
    process.StartInfo.ArgumentList.Add("--dbname");
    process.StartInfo.ArgumentList.Add(testDb);
    process.StartInfo.Environment["PGDATABASE"] = testDb;
    process.Start();
    var errors = process.StandardError.ReadToEndAsync();
    using var decryptor = new AesGcm(key, 16);
    var length = new byte[4];
    while (input.Position < input.Length)
    {
        await input.ReadExactlyAsync(length);
        var count = BinaryPrimitives.ReadInt32LittleEndian(length);
        if (count is < 1 or > chunkSize) throw new InvalidDataException("Invalid chunk length.");
        var nonce = new byte[12];
        var tag = new byte[16];
        var ciphertext = new byte[count];
        var plain = new byte[count];
        await input.ReadExactlyAsync(nonce);
        await input.ReadExactlyAsync(tag);
        await input.ReadExactlyAsync(ciphertext);
        decryptor.Decrypt(nonce, ciphertext, tag, plain);
        try { await process.StandardInput.BaseStream.WriteAsync(plain); }
        catch (IOException ex) { throw new InvalidOperationException("pg_restore closed input: " + (await errors)[..Math.Min(300, (await errors).Length)], ex); }
    }
    process.StandardInput.Close();
    await process.WaitForExitAsync();
    var errorText = await errors;
    if (process.ExitCode != 0)
        throw new InvalidOperationException("pg_restore failed: " + errorText[..Math.Min(300, errorText.Length)]);
    Console.WriteLine($"Restore test passed for database {testDb}.");
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine("Restore test failed: " + ex.Message);
    return 1;
}
