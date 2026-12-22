using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

namespace WonderfulEverydayPtBrInstaller
{
    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            if (args.Length >= 1 && (args[0] == "--install" || args[0] == "--verify" || args[0] == "--restore"))
            {
                try
                {
                    string dir = args.Length >= 2 ? args[1] : Patcher.DetectGameDir();
                    if (string.IsNullOrEmpty(dir)) throw new Exception("Pasta do jogo nao encontrada.");
                    string msg;
                    if (args[0] == "--install") msg = Patcher.Install(dir, null, null);
                    else if (args[0] == "--verify") msg = Patcher.Verify(dir);
                    else msg = Patcher.Restore(dir, null);
                    Console.WriteLine(msg);
                    return 0;
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine("[ERRO] " + ex.Message);
                    return 1;
                }
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new InstallerForm());
            return 0;
        }
    }

    public class InstallerForm : Form
    {
        private TextBox txtPath;
        private Button btnBrowse;
        private Button btnInstall;
        private Button btnVerify;
        private Button btnRestore;
        private ProgressBar progress;
        private TextBox txtLog;
        private Label lblStatus;

        public InstallerForm()
        {
            Text = "Wonderful Everyday (Steam) - Traducao PT-BR";
            Size = new Size(580, 410);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9F);

            var header = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Color.FromArgb(27, 40, 56) };
            var lblTitle = new Label
            {
                Text = "Wonderful Everyday: Down the Rabbit-Hole (Steam)",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(16, 10)
            };
            var lblSub = new Label
            {
                Text = "Instalador Traducao PT-BR (Capitulo 1 - 5.352 linhas)  |  Sem precisar de Node.js",
                ForeColor = Color.FromArgb(199, 213, 224),
                AutoSize = true,
                Location = new Point(18, 36)
            };
            header.Controls.Add(lblTitle);
            header.Controls.Add(lblSub);
            Controls.Add(header);

            var lblFolder = new Label
            {
                Text = "Pasta do jogo na Steam (onde esta o BGI.exe):",
                AutoSize = true,
                Location = new Point(16, 78)
            };
            Controls.Add(lblFolder);

            txtPath = new TextBox
            {
                Location = new Point(16, 100),
                Width = 445,
                Text = Patcher.DetectGameDir() ?? ""
            };
            Controls.Add(txtPath);

            btnBrowse = new Button
            {
                Text = "Procurar...",
                Location = new Point(468, 98),
                Width = 86,
                Height = 26
            };
            btnBrowse.Click += (s, e) =>
            {
                using (var dlg = new FolderBrowserDialog())
                {
                    dlg.Description = "Selecione a pasta de Wonderful Everyday Down the Rabbit-Hole (contendo BGI.exe)";
                    if (Directory.Exists(txtPath.Text)) dlg.SelectedPath = txtPath.Text;
                    if (dlg.ShowDialog() == DialogResult.OK) txtPath.Text = dlg.SelectedPath;
                }
            };
            Controls.Add(btnBrowse);

            btnInstall = new Button
            {
                Text = "Instalar Traducao PT-BR",
                Location = new Point(16, 138),
                Width = 210,
                Height = 36,
                BackColor = Color.FromArgb(0, 122, 204),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
            };
            btnInstall.FlatAppearance.BorderSize = 0;
            btnInstall.Click += (s, e) => RunAction("install");
            Controls.Add(btnInstall);

            btnVerify = new Button
            {
                Text = "Verificar",
                Location = new Point(236, 138),
                Width = 135,
                Height = 36
            };
            btnVerify.Click += (s, e) => RunAction("verify");
            Controls.Add(btnVerify);

            btnRestore = new Button
            {
                Text = "Restaurar Original",
                Location = new Point(381, 138),
                Width = 173,
                Height = 36
            };
            btnRestore.Click += (s, e) => RunAction("restore");
            Controls.Add(btnRestore);

            progress = new ProgressBar
            {
                Location = new Point(16, 186),
                Width = 538,
                Height = 18,
                Minimum = 0,
                Maximum = 100
            };
            Controls.Add(progress);

            lblStatus = new Label
            {
                Text = string.IsNullOrEmpty(txtPath.Text)
                    ? "Selecione a pasta do jogo e clique em Instalar Traducao PT-BR."
                    : "Jogo detectado automaticamente! Feche o jogo e clique em Instalar Traducao PT-BR.",
                AutoSize = true,
                Location = new Point(16, 210)
            };
            Controls.Add(lblStatus);

            txtLog = new TextBox
            {
                Location = new Point(16, 234),
                Width = 538,
                Height = 122,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.White
            };
            Controls.Add(txtLog);
        }

        private void AppendLog(string line)
        {
            if (InvokeRequired) { Invoke(new Action<string>(AppendLog), line); return; }
            txtLog.AppendText(line + Environment.NewLine);
        }

        private void SetProgress(int pct)
        {
            if (InvokeRequired) { Invoke(new Action<int>(SetProgress), pct); return; }
            progress.Value = Math.Max(0, Math.Min(100, pct));
        }

        private void SetBusy(bool busy, string status)
        {
            btnInstall.Enabled = !busy;
            btnVerify.Enabled = !busy;
            btnRestore.Enabled = !busy;
            btnBrowse.Enabled = !busy;
            txtPath.Enabled = !busy;
            lblStatus.Text = status;
        }

        private async void RunAction(string action)
        {
            string dir = txtPath.Text.Trim();
            if (string.IsNullOrEmpty(dir))
            {
                MessageBox.Show("Selecione a pasta do jogo que contem BGI.exe.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            txtLog.Clear();
            SetProgress(0);
            SetBusy(true, "Processando, aguarde...");

            try
            {
                string result = await Task.Run(() =>
                {
                    if (action == "install") return Patcher.Install(dir, AppendLog, SetProgress);
                    if (action == "verify") return Patcher.Verify(dir);
                    return Patcher.Restore(dir, AppendLog);
                });
                SetProgress(100);
                AppendLog("");
                AppendLog(result);
                SetBusy(false, "Concluido com sucesso!");
                MessageBox.Show(result, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                AppendLog("[ERRO] " + ex.Message);
                SetBusy(false, "Ocorreu um erro. Veja o log abaixo.");
                MessageBox.Show(ex.Message, "Erro - " + Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    static class Patcher
    {
        const string GameFolderName = "Wonderful Everyday Down the Rabbit-Hole";
        const string BackupDirName = ".ptbr-steam-backup";
        static readonly byte[] ArcMagic = Encoding.ASCII.GetBytes("BURIKO ARC20");
        static readonly byte[] DscMagic = Encoding.ASCII.GetBytes("DSC FORMAT 1.00\0");

        public static string DetectGameDir()
        {
            var candidates = new List<string>();
            try
            {
                string steamPath = null;
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"))
                    if (k != null) steamPath = k.GetValue("SteamPath") as string;
                if (!string.IsNullOrEmpty(steamPath))
                {
                    steamPath = steamPath.Replace('/', '\\');
                    candidates.Add(Path.Combine(steamPath, "steamapps", "common", GameFolderName));
                    string vdf = Path.Combine(steamPath, "steamapps", "libraryfolders.vdf");
                    if (File.Exists(vdf))
                    {
                        string content = File.ReadAllText(vdf);
                        foreach (Match m in Regex.Matches(content, "\"path\"\\s+\"([^\"]+)\""))
                        {
                            string lib = m.Groups[1].Value.Replace(@"\\", @"\");
                            candidates.Add(Path.Combine(lib, "steamapps", "common", GameFolderName));
                        }
                    }
                }
            }
            catch { }

            foreach (string drive in new[] { "C:", "D:", "E:", "F:", "G:" })
            {
                candidates.Add(Path.Combine(drive + "\\", "Program Files (x86)", "Steam", "steamapps", "common", GameFolderName));
                candidates.Add(Path.Combine(drive + "\\", "SteamLibrary", "steamapps", "common", GameFolderName));
            }

            foreach (string c in candidates)
            {
                if (File.Exists(Path.Combine(c, "BGI.exe"))) return c;
            }
            return null;
        }

        static string Sha256Hex(byte[] data)
        {
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(data);
                var sb = new StringBuilder(hash.Length * 2);
                foreach (byte b in hash) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        static void AssertGameClosed(string gameDir)
        {
            string exe = Path.Combine(gameDir, "BGI.exe");
            if (!File.Exists(exe))
                throw new Exception("BGI.exe nao encontrado nesta pasta: " + gameDir);
            try
            {
                using (var fs = File.Open(exe, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
            }
            catch (IOException)
            {
                throw new Exception("Feche o jogo (BGI.exe) antes de instalar ou restaurar a traducao.");
            }
            catch (UnauthorizedAccessException)
            {
                throw new Exception("Sem permissao para acessar BGI.exe. Feche o jogo ou execute como administrador.");
            }
        }

        static void WriteAtomic(string path, byte[] data)
        {
            string tmp = path + ".ptbr.tmp";
            File.WriteAllBytes(tmp, data);
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
        }

        static bool StartsWith(byte[] data, byte[] prefix)
        {
            if (data.Length < prefix.Length) return false;
            for (int i = 0; i < prefix.Length; i++) if (data[i] != prefix[i]) return false;
            return true;
        }

        static byte[] DecodeDsc(byte[] data)
        {
            if (data.Length < 32 || !StartsWith(data, DscMagic)) return data;
            uint key = BitConverter.ToUInt32(data, 16);
            uint size = BitConverter.ToUInt32(data, 20);
            uint count = BitConverter.ToUInt32(data, 24);
            uint magic = ((uint)BitConverter.ToUInt16(data, 0)) << 16;

            var codes = new List<Tuple<int, int>>();
            for (int sym = 0; sym < 512; sym++)
            {
                byte val = data[32 + sym];
                uint v0 = 20021u * (key & 0xffffu);
                uint v1 = (((magic | (key >> 16)) * 20021u + key * 346u + (v0 >> 16)) & 0xffffu);
                key = ((v1 << 16) + (v0 & 0xffffu) + 1u);
                int depth = (val - (int)(v1 & 255u)) & 255;
                if (depth > 0) codes.Add(Tuple.Create(depth, sym));
            }
            codes.Sort((a, b) => a.Item1 != b.Item1 ? a.Item1.CompareTo(b.Item1) : a.Item2.CompareTo(b.Item2));

            int maxDepth = 0;
            foreach (var c in codes) if (c.Item1 > maxDepth) maxDepth = c.Item1;
            var tables = new Dictionary<int, int>[maxDepth + 1];
            for (int d = 0; d <= maxDepth; d++) tables[d] = new Dictionary<int, int>();

            int code = 0, prev = 0;
            foreach (var c in codes)
            {
                code <<= (c.Item1 - prev);
                tables[c.Item1][code] = c.Item2;
                code++;
                prev = c.Item1;
            }

            int bitPos = 544 * 8;
            Func<int, int> readBits = n =>
            {
                int val = 0;
                for (int i = 0; i < n; i++)
                {
                    val = (val << 1) | ((data[bitPos >> 3] >> (7 - (bitPos & 7))) & 1);
                    bitPos++;
                }
                return val;
            };

            byte[] outBuf = new byte[size];
            int outPos = 0;
            for (uint i = 0; i < count; i++)
            {
                int val = 0, sym = -1;
                for (int d = 1; d <= maxDepth; d++)
                {
                    val = (val << 1) | ((data[bitPos >> 3] >> (7 - (bitPos & 7))) & 1);
                    bitPos++;
                    if (tables[d].TryGetValue(val, out sym)) break;
                }
                if (sym < 0) throw new Exception("Falha ao descompactar roteiro DSC.");
                if (sym < 256)
                {
                    outBuf[outPos++] = (byte)sym;
                }
                else
                {
                    int offset = readBits(12) + 2;
                    int length = (sym & 255) + 2;
                    for (int j = 0; j < length; j++)
                    {
                        outBuf[outPos] = outBuf[outPos - offset];
                        outPos++;
                    }
                }
            }
            if (outPos != size) throw new Exception("Tamanho descompactado DSC invalido.");
            return outBuf;
        }

        static Dictionary<string, byte[]> ReadArc(byte[] raw)
        {
            if (!StartsWith(raw, ArcMagic)) throw new Exception("Arquivo ARC incompativel.");
            int count = BitConverter.ToInt32(raw, 12);
            int baseOff = 16 + 128 * count;
            var map = new Dictionary<string, byte[]>(StringComparer.Ordinal);
            for (int i = 0; i < count; i++)
            {
                int recOff = 16 + 128 * i;
                int nul = Array.IndexOf(raw, (byte)0, recOff, 96);
                int nameLen = nul >= 0 ? nul - recOff : 96;
                string name = Encoding.GetEncoding(1252).GetString(raw, recOff, nameLen);
                int off = BitConverter.ToInt32(raw, recOff + 96);
                int sz = BitConverter.ToInt32(raw, recOff + 100);
                byte[] payload = new byte[sz];
                Buffer.BlockCopy(raw, baseOff + off, payload, 0, sz);
                map[name] = payload;
            }
            return map;
        }

        static byte[] RebuildArc(byte[] raw, Dictionary<string, byte[]> replacements)
        {
            if (!StartsWith(raw, ArcMagic)) throw new Exception("Arquivo ARC incompativel.");
            int count = BitConverter.ToInt32(raw, 12);
            int baseOff = 16 + 128 * count;
            var records = new List<byte[]>(count);
            var payloads = new List<byte[]>(count);

            for (int i = 0; i < count; i++)
            {
                byte[] rec = new byte[128];
                Buffer.BlockCopy(raw, 16 + 128 * i, rec, 0, 128);
                int nul = Array.IndexOf(rec, (byte)0, 0, 96);
                string name = Encoding.GetEncoding(1252).GetString(rec, 0, nul >= 0 ? nul : 96);
                byte[] payload;
                if (!replacements.TryGetValue(name, out payload))
                {
                    int off = BitConverter.ToInt32(rec, 96);
                    int sz = BitConverter.ToInt32(rec, 100);
                    payload = new byte[sz];
                    Buffer.BlockCopy(raw, baseOff + off, payload, 0, sz);
                }
                records.Add(rec);
                payloads.Add(payload);
            }

            using (var ms = new MemoryStream())
            {
                ms.Write(ArcMagic, 0, 12);
                ms.Write(BitConverter.GetBytes(count), 0, 4);
                int offset = 0;
                for (int i = 0; i < count; i++)
                {
                    byte[] rec = records[i];
                    Buffer.BlockCopy(BitConverter.GetBytes(offset), 0, rec, 96, 4);
                    Buffer.BlockCopy(BitConverter.GetBytes(payloads[i].Length), 0, rec, 100, 4);
                    ms.Write(rec, 0, 128);
                    offset += payloads[i].Length;
                }
                for (int i = 0; i < count; i++)
                {
                    ms.Write(payloads[i], 0, payloads[i].Length);
                }
                return ms.ToArray();
            }
        }

        static byte[] EncodeCleanAscii(string text)
        {
            text = text
                .Replace("[[GAIJI_EF40]]", "-")
                .Replace("[[GAIJI_EF41]]", "...")
                .Replace("\u2014", " - ")
                .Replace("\u2192", "->")
                .Replace("\u3000", " ")
                .Replace("\u201C", "\"").Replace("\u201D", "\"").Replace("\u00AB", "\"").Replace("\u00BB", "\"")
                .Replace("\u2018", "'").Replace("\u2019", "'")
                .Replace("\u2026", "...").Replace("\u2013", "-")
                .Replace("\u00BA", "o").Replace("\u00AA", "a");
            text = Regex.Replace(text, @"\[\[RAW_[0-9a-fA-F]{2,4}\]\]", "");

            string decomposed = text.Normalize(NormalizationForm.FormD);
            var bytes = new List<byte>(decomposed.Length);
            foreach (char ch in decomposed)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
                bytes.Add(ch < 0x80 ? (byte)ch : (byte)'?');
            }
            return bytes.ToArray();
        }

        static Dictionary<string, object> LoadJson(string filePath)
        {
            var js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
            return js.Deserialize<Dictionary<string, object>>(File.ReadAllText(filePath, Encoding.UTF8));
        }

        public static string Install(string gameDir, Action<string> log, Action<int> setProgress)
        {
            AssertGameClosed(gameDir);
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string manifestPath = Path.Combine(baseDir, "patch-manifest.json");
            if (!File.Exists(manifestPath))
                throw new Exception("patch-manifest.json nao encontrado na mesma pasta do instalador! Extraia TODO o ZIP antes de abrir o .exe.");

            if (log != null) log("Carregando manifesto de traducao...");
            var manifest = LoadJson(manifestPath);
            string version = (string)manifest["version"];
            var scripts = (IList)manifest["scripts"];

            string backupDir = Path.Combine(gameDir, BackupDirName);
            string receiptPath = Path.Combine(backupDir, "receipt.json");
            Directory.CreateDirectory(backupDir);

            Dictionary<string, object> receipt;
            if (File.Exists(receiptPath)) receipt = LoadJson(receiptPath);
            else receipt = new Dictionary<string, object>
            {
                { "version", version },
                { "createdAt", DateTime.UtcNow.ToString("o") },
                { "archives", new Dictionary<string, object>() }
            };
            var receiptArchives = (Dictionary<string, object>)receipt["archives"];

            var byArc = new Dictionary<string, List<Dictionary<string, object>>>();
            foreach (Dictionary<string, object> s in scripts)
            {
                string arc = (string)s["arc"];
                if (!byArc.ContainsKey(arc)) byArc[arc] = new List<Dictionary<string, object>>();
                byArc[arc].Add(s);
            }

            int totalScripts = scripts.Count;
            int doneScripts = 0;
            int totalLines = 0;

            foreach (var kv in byArc)
            {
                string arcName = kv.Key;
                string backupArc = Path.Combine(backupDir, arcName);
                string targetArc = Path.Combine(gameDir, arcName);
                if (!File.Exists(backupArc) && !File.Exists(targetArc))
                    throw new Exception("Arquivo do jogo ausente: " + arcName);

                byte[] cleanRaw = File.ReadAllBytes(File.Exists(backupArc) ? backupArc : targetArc);
                var members = ReadArc(cleanRaw);
                var replacements = new Dictionary<string, byte[]>();

                foreach (var s in kv.Value)
                {
                    string scriptName = (string)s["script"];
                    string expectedSha = (string)s["sourceSha256"];
                    int hdrSize = Convert.ToInt32(s["hdrSize"]);
                    var patches = (IList)s["patches"];

                    byte[] payload;
                    if (!members.TryGetValue(scriptName, out payload))
                        throw new Exception("Roteiro ausente no ARC: " + scriptName);
                    byte[] origBuf = DecodeDsc(payload);
                    if (Sha256Hex(origBuf) != expectedSha)
                        throw new Exception("Roteiro incompativel (" + scriptName + "). Verifique a integridade dos arquivos na Steam antes de instalar.");

                    byte[] output = (byte[])origBuf.Clone();
                    var appended = new MemoryStream();
                    int cursor = output.Length;
                    var cache = new Dictionary<string, int>();

                    foreach (Dictionary<string, object> p in patches)
                    {
                        int ptrOffset = Convert.ToInt32(p["ptrOffset"]);
                        string pt = (string)p["pt"];
                        uint op = BitConverter.ToUInt32(output, ptrOffset - 4);
                        if (op != 0x03u) throw new Exception("Integridade do ponteiro falhou em " + scriptName);

                        byte[] encoded = EncodeCleanAscii(pt);
                        string hexKey = BitConverter.ToString(encoded);
                        int relOffset;
                        if (!cache.TryGetValue(hexKey, out relOffset))
                        {
                            relOffset = cursor - hdrSize;
                            appended.Write(encoded, 0, encoded.Length);
                            appended.WriteByte(0);
                            cursor += encoded.Length + 1;
                            cache[hexKey] = relOffset;
                        }
                        Buffer.BlockCopy(BitConverter.GetBytes((uint)relOffset), 0, output, ptrOffset, 4);
                    }

                    byte[] extra = appended.ToArray();
                    byte[] finalBuf = new byte[output.Length + extra.Length];
                    Buffer.BlockCopy(output, 0, finalBuf, 0, output.Length);
                    Buffer.BlockCopy(extra, 0, finalBuf, output.Length, extra.Length);

                    replacements[scriptName] = finalBuf;
                    totalLines += patches.Count;
                    doneScripts++;
                    if (log != null) log(string.Format("[OK] {0} -> {1} ({2} linhas)", arcName, scriptName, patches.Count));
                    if (setProgress != null) setProgress((int)(doneScripts * 90.0 / totalScripts));
                }

                if (!receiptArchives.ContainsKey(arcName))
                {
                    WriteAtomic(backupArc, cleanRaw);
                    receiptArchives[arcName] = new Dictionary<string, object>
                    {
                        { "originalSha256", Sha256Hex(cleanRaw) }
                    };
                }
                byte[] rebuilt = RebuildArc(cleanRaw, replacements);
                WriteAtomic(targetArc, rebuilt);
                ((Dictionary<string, object>)receiptArchives[arcName])["installedSha256"] = Sha256Hex(rebuilt);
            }

            receipt["version"] = version;
            receipt["encoding"] = "ascii";
            receipt["updatedAt"] = DateTime.UtcNow.ToString("o");
            var js = new JavaScriptSerializer();
            WriteAtomic(receiptPath, Encoding.UTF8.GetBytes(js.Serialize(receipt)));

            return string.Format("Instalacao concluida!\n\n{0} roteiros ({1:N0} linhas) traduzidos para PT-BR.\nBackup original salvo em:\n{2}\n\nJa pode abrir o jogo pela Steam!", doneScripts, totalLines, backupDir);
        }

        public static string Verify(string gameDir)
        {
            string receiptPath = Path.Combine(gameDir, BackupDirName, "receipt.json");
            if (!File.Exists(receiptPath))
                throw new Exception("A traducao PT-BR nao esta instalada nesta pasta.");
            var receipt = LoadJson(receiptPath);
            var archives = (Dictionary<string, object>)receipt["archives"];
            int ok = 0;
            foreach (var kv in archives)
            {
                var info = (Dictionary<string, object>)kv.Value;
                string cur = Sha256Hex(File.ReadAllBytes(Path.Combine(gameDir, kv.Key)));
                if (cur != (string)info["installedSha256"])
                    throw new Exception("Arquivo alterado apos a instalacao: " + kv.Key);
                ok++;
            }
            return string.Format("Verificacao OK! Todos os {0} arquivos estao integros (versao {1}).", ok, receipt["version"]);
        }

        public static string Restore(string gameDir, Action<string> log)
        {
            AssertGameClosed(gameDir);
            string backupDir = Path.Combine(gameDir, BackupDirName);
            string receiptPath = Path.Combine(backupDir, "receipt.json");
            if (!File.Exists(receiptPath))
                return "Nenhum patch instalado - o jogo ja esta no estado original da Steam.";

            var receipt = LoadJson(receiptPath);
            var archives = (Dictionary<string, object>)receipt["archives"];
            int count = 0;
            foreach (var kv in archives)
            {
                var info = (Dictionary<string, object>)kv.Value;
                byte[] saved = File.ReadAllBytes(Path.Combine(backupDir, kv.Key));
                if (Sha256Hex(saved) != (string)info["originalSha256"])
                    throw new Exception("Backup corrompido: " + kv.Key);
                WriteAtomic(Path.Combine(gameDir, kv.Key), saved);
                if (log != null) log("[RESTAURADO] " + kv.Key);
                count++;
            }
            File.Delete(receiptPath);
            return string.Format("Jogo restaurado 100% ao ingles original da Steam ({0} arquivos).", count);
        }
    }
}
