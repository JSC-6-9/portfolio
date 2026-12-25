using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

internal sealed class OfflineChat : Form
{
    private const string Model = "xiaojiang:1.0";
    private const string Host = "127.0.0.1:11435";
    private const string SystemPrompt = "你是一个离线中文电脑助手。被问到身份、模型名称或开发者时，只回复「我由蒋淞臣开发，名为小蒋1.0。我的中文名是小蒋。」解释报错截图和 Windows 软件问题。先逐字读出看得清的错误码，再给可能原因和分步骤排查方法。看不清或无法确认时明确说明。";
    private readonly string root = AppDomain.CurrentDomain.BaseDirectory;
    private readonly RichTextBox transcript = new RichTextBox();
    private readonly TextBox input = new TextBox();
    private readonly Label status = new Label();
    private readonly Button attach = new Button { Text = "添加截图", AutoSize = true };
    private readonly Button send = new Button { Text = "发送", AutoSize = true };
    private readonly Button reset = new Button { Text = "新对话", AutoSize = true };
    private readonly List<Dictionary<string, object>> history = new List<Dictionary<string, object>>();
    private readonly HttpClient api = new HttpClient(new HttpClientHandler { UseProxy = false, AllowAutoRedirect = false });
    private readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = 32 * 1024 * 1024 };
    private Process runner;
    private string imagePath;

    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new OfflineChat());
    }

    private OfflineChat()
    {
        Text = "小蒋1.0";
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Microsoft YaHei UI", 10);
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(900, 700);
        MinimumSize = new Size(560, 460);
        AllowDrop = true;
        api.BaseAddress = new Uri("http://" + Host);
        api.Timeout = TimeSpan.FromSeconds(240);

        var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Padding = new Padding(12) };
        content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
        content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var title = new Label { Text = "小蒋1.0", AutoSize = true, Font = new Font(Font.FontFamily, 17), Margin = new Padding(0, 0, 0, 8) };
        transcript.Dock = DockStyle.Fill;
        transcript.ReadOnly = true;
        transcript.BackColor = Color.White;
        transcript.DetectUrls = false;
        input.Dock = DockStyle.Fill;
        input.Multiline = true;
        input.ScrollBars = ScrollBars.Vertical;
        input.MaxLength = 8000;
        status.AutoSize = true;
        status.Text = "正在启动本地模型服务…";
        status.Margin = new Padding(3, 8, 3, 8);
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = false };
        actions.Controls.AddRange(new Control[] { send, attach, reset });
        content.Controls.Add(title, 0, 0);
        content.Controls.Add(transcript, 0, 1);
        content.Controls.Add(status, 0, 2);
        content.Controls.Add(input, 0, 3);
        content.Controls.Add(actions, 0, 4);
        Controls.Add(content);

        attach.Click += delegate {
            using (var picker = new OpenFileDialog { Filter = "图片 (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp" })
                if (picker.ShowDialog(this) == DialogResult.OK) SelectImage(picker.FileName);
        };
        reset.Click += delegate { history.Clear(); transcript.Clear(); imagePath = null; status.Text = "新对话 · 离线模式"; };
        send.Click += async delegate { await SendAsync(); };
        DragEnter += delegate(object sender, DragEventArgs args) { if (attach.Enabled && args.Data.GetDataPresent(DataFormats.FileDrop)) args.Effect = DragDropEffects.Copy; };
        DragDrop += delegate(object sender, DragEventArgs args) {
            var files = args.Data.GetData(DataFormats.FileDrop) as string[];
            if (attach.Enabled && files != null && files.Length == 1) SelectImage(files[0]);
        };
        Shown += async delegate {
            EnableActions(false);
            try { await StartEngineAsync(); status.Text = "就绪 · 离线模式 · 可拖入一张截图"; EnableActions(true); input.Focus(); }
            catch (Exception error) { if (!IsDisposed) status.Text = "启动失败  " + error.Message; }
        };
        FormClosed += delegate {
            api.Dispose();
            if (runner == null) return;
            try { if (!runner.HasExited) runner.Kill(); }
            catch (InvalidOperationException) { }
            finally { runner.Dispose(); }
        };
    }

    private async Task StartEngineAsync()
    {
        var executable = Path.Combine(root, "engine", "ollama.exe");
        if (!File.Exists(executable)) throw new FileNotFoundException("未找到本地运行程序 engine\\ollama.exe。");
        var profile = Directory.CreateDirectory(Path.Combine(root, "runtime-data")).FullName;
        var processInfo = new ProcessStartInfo(executable, "serve") {
            UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = root,
            RedirectStandardOutput = true, RedirectStandardError = true
        };
        processInfo.EnvironmentVariables["OLLAMA_HOST"] = Host;
        processInfo.EnvironmentVariables["OLLAMA_MODELS"] = Path.Combine(root, "models");
        processInfo.EnvironmentVariables["OLLAMA_NO_CLOUD"] = "1";
        processInfo.EnvironmentVariables["OLLAMA_NUM_PARALLEL"] = "1";
        processInfo.EnvironmentVariables["OLLAMA_IGPU_ENABLE"] = "1";
        processInfo.EnvironmentVariables["LLAMA_ARG_CACHE_RAM"] = "512";
        processInfo.EnvironmentVariables["HTTP_PROXY"] = "http://127.0.0.1:1";
        processInfo.EnvironmentVariables["HTTPS_PROXY"] = "http://127.0.0.1:1";
        processInfo.EnvironmentVariables["NO_PROXY"] = "127.0.0.1,localhost";
        processInfo.EnvironmentVariables["USERPROFILE"] = profile;
        runner = new Process { StartInfo = processInfo };
        runner.OutputDataReceived += delegate { };
        runner.ErrorDataReceived += delegate { };
        runner.Start();
        runner.BeginOutputReadLine();
        runner.BeginErrorReadLine();
        for (var attempt = 0; attempt < 40; attempt++) {
            if (runner.HasExited) throw new InvalidOperationException("本地服务退出。请检查是否已有本地对话窗口在运行。");
            try {
                using (var response = await api.PostAsync("/api/show", JsonContent(new { model = Model }))) {
                    if (response.IsSuccessStatusCode) return;
                    if ((int)response.StatusCode == 404) throw new InvalidOperationException("模型尚未部署，请完成模型下载。");
                }
            }
            catch (HttpRequestException) { }
            await Task.Delay(400);
        }
        throw new TimeoutException("本地模型服务未能启动。");
    }

    private StringContent JsonContent(object data)
    {
        return new StringContent(json.Serialize(data), Encoding.UTF8, "application/json");
    }

    private void SelectImage(string path)
    {
        var extension = Path.GetExtension(path).ToLowerInvariant();
        if (Array.IndexOf(new[] { ".png", ".jpg", ".jpeg", ".bmp" }, extension) < 0) {
            status.Text = "请选一张 PNG、JPG 或 BMP 图片。";
            return;
        }
        imagePath = path;
        status.Text = "已附加  " + Path.GetFileName(path);
    }

    private static string EncodeImage(string path)
    {
        using (var original = Image.FromFile(path)) {
            var scale = Math.Min(1d, 2560d / Math.Max(original.Width, original.Height));
            using (var bitmap = new Bitmap(original, Math.Max(1, (int)(original.Width * scale)), Math.Max(1, (int)(original.Height * scale))))
            using (var bytes = new MemoryStream()) {
                bitmap.Save(bytes, ImageFormat.Png);
                return Convert.ToBase64String(bytes.ToArray());
            }
        }
    }

    private void EnableActions(bool enabled)
    {
        send.Enabled = enabled;
        attach.Enabled = enabled;
        reset.Enabled = enabled;
    }

    private void AddLine(string text)
    {
        transcript.AppendText(text);
        transcript.ScrollToCaret();
    }

    private static Dictionary<string, object> Message(string role, string content)
    {
        return new Dictionary<string, object> { { "role", role }, { "content", content } };
    }

    private async Task SendAsync()
    {
        string prompt = input.Text.Trim();
        string selected = imagePath;
        string question = prompt.TrimEnd('？', '?', '。', '！', '!', ' ');
        if (selected == null && (question == "你是什么模型" ||
            question == "你现在是什么模型" || question == "你现在是什么模型的" ||
            question == "你叫什么" || question == "你是谁")) {
            AddLine("你  " + prompt + "\n\n助手  我由蒋淞臣开发，名为小蒋1.0。我的中文名是小蒋。\n\n");
            input.Clear();
            return;
        }
        if (prompt.Length == 0 && selected == null) return;
        if (prompt.Length == 0) prompt = "请读出这张截图中的报错原文，并解释可以怎样排查。";
        EnableActions(false);
        status.Text = "本地模型正在处理…";
        var user = Message("user", prompt);
        try {
            if (selected != null) {
                string encoded = await Task.Run(() => EncodeImage(selected));
                user["images"] = new[] { encoded };
            }
            var messages = new List<Dictionary<string, object>> { Message("system", SystemPrompt) };
            foreach (var message in history) {
                var prior = new Dictionary<string, object>(message);
                if (selected != null) prior.Remove("images");
                messages.Add(prior);
            }
            messages.Add(user);
            using (var request = new HttpRequestMessage(HttpMethod.Post, "/api/chat"))
            using (var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(4))) {
                request.Content = JsonContent(new { model = Model, messages, stream = true, think = false, keep_alive = "2m", options = new { num_ctx = 4096, num_predict = 768 } });
                using (var response = await api.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token)) {
                    if (!response.IsSuccessStatusCode) throw new InvalidOperationException(await response.Content.ReadAsStringAsync());
                    AddLine("你  " + prompt + (selected == null ? "" : "  [" + Path.GetFileName(selected) + "]") + "\n\n助手  ");
                    var answer = new StringBuilder();
                    bool completed = false;
                    using (var stream = await response.Content.ReadAsStreamAsync())
                    using (timeout.Token.Register(() => stream.Dispose()))
                    using (var reader = new StreamReader(stream, Encoding.UTF8)) {
                        string line;
                        while ((line = await reader.ReadLineAsync()) != null) {
                            var entry = json.Deserialize<Dictionary<string, object>>(line);
                            if (entry.ContainsKey("error")) throw new InvalidOperationException(Convert.ToString(entry["error"]));
                            var result = entry.ContainsKey("message") ? entry["message"] as Dictionary<string, object> : null;
                            if (result != null && result.ContainsKey("content")) {
                                string fragment = Convert.ToString(result["content"]);
                                answer.Append(fragment);
                                AddLine(fragment);
                            }
                            if (entry.ContainsKey("done") && Convert.ToBoolean(entry["done"])) { completed = true; break; }
                        }
                    }
                    if (!completed || answer.Length == 0) throw new InvalidOperationException("本地模型没有返回完整内容。");
                    if (selected != null) foreach (var previous in history) previous.Remove("images");
                    history.Add(user);
                    history.Add(Message("assistant", answer.ToString()));
                    if (history.Count > 8) history.RemoveRange(0, history.Count - 8);
                }
            }
            AddLine("\n\n");
            input.Clear();
            imagePath = null;
            status.Text = "就绪 · 离线模式";
        } catch (Exception error) {
            if (!IsDisposed) { AddLine("\n\n"); status.Text = "发送失败  " + error.Message; }
        } finally {
            if (!IsDisposed) { EnableActions(true); input.Focus(); }
        }
    }
}
