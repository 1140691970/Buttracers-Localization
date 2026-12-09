using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace ButtracersInstaller
{
    internal class InstallerForm : Form
    {
        private class LangOption
        {
            public string Label;
            public string Code;
            public LangOption(string label, string code) { Label = label; Code = code; }
            public override string ToString() { return Label; }
        }

        private readonly Color BgColor = Color.FromArgb(20, 23, 30);
        private readonly Color CardColor = Color.FromArgb(30, 34, 44);
        private readonly Color BorderColor = Color.FromArgb(52, 58, 74);
        private readonly Color TextColor = Color.FromArgb(240, 244, 248);
        private readonly Color MutedColor = Color.FromArgb(164, 174, 190);
        private readonly Color AccentGreen = Color.FromArgb(34, 181, 115);
        private readonly Color AccentRed = Color.FromArgb(215, 65, 75);
        private readonly Color AccentBlue = Color.FromArgb(59, 130, 246);
        private readonly Color NeutralBtn = Color.FromArgb(48, 54, 68);

        private TextBox _pathBox;
        private ComboBox _langCombo;
        private Label _statusBadge;
        private Label _statusDetail;
        private Button _btnDetect;
        private Button _btnBrowse;
        private Button _btnInstall;
        private Button _btnUninstall;
        private Button _btnLaunch;
        private TextBox _logBox;

        public InstallerForm()
        {
            Text = "Buttracers 多语言汉化 Mod 安装器 v" + ModManager.ModVersion + " - 作者：kk";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(700, 628);
            BackColor = BgColor;
            ForeColor = TextColor;
            Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Regular);

            BuildUI();
            AutoDetectPath();
        }

        private void BuildUI()
        {
            // 顶部标题栏
            Panel header = new Panel();
            header.Location = new Point(0, 0);
            header.Size = new Size(700, 84);
            header.BackColor = Color.FromArgb(26, 30, 40);
            Controls.Add(header);

            Label title = new Label();
            title.Text = "Buttracers 多语言汉化 Mod 安装器";
            title.Font = new Font("Microsoft YaHei UI", 15f, FontStyle.Bold);
            title.ForeColor = Color.White;
            title.AutoSize = true;
            title.Location = new Point(24, 14);
            header.Controls.Add(title);

            Label authorBadge = new Label();
            authorBadge.Text = "v" + ModManager.ModVersion + " · 作者：kk";
            authorBadge.Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold);
            authorBadge.ForeColor = Color.FromArgb(130, 210, 255);
            authorBadge.AutoSize = true;
            authorBadge.Location = new Point(540, 20);
            header.Controls.Add(authorBadge);

            Label subtitle = new Label();
            subtitle.Text = "支持 简体中文 / 繁體中文 / English 无缝切换 · 非侵入式 BepInEx 挂载 · 可扩展多语种架构";
            subtitle.Font = new Font("Microsoft YaHei UI", 9f);
            subtitle.ForeColor = MutedColor;
            subtitle.AutoSize = true;
            subtitle.Location = new Point(26, 48);
            header.Controls.Add(subtitle);

            // 游戏路径卡片
            Panel pathCard = CreateCard(24, 100, 652, 92);
            Controls.Add(pathCard);

            Label pathLabel = new Label();
            pathLabel.Text = "游戏安装路径（包含 BUTTRACERS.exe 的目录）";
            pathLabel.Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold);
            pathLabel.ForeColor = TextColor;
            pathLabel.AutoSize = true;
            pathLabel.Location = new Point(16, 12);
            pathCard.Controls.Add(pathLabel);

            _pathBox = new TextBox();
            _pathBox.Location = new Point(16, 42);
            _pathBox.Size = new Size(432, 28);
            _pathBox.BackColor = Color.FromArgb(18, 20, 26);
            _pathBox.ForeColor = TextColor;
            _pathBox.BorderStyle = BorderStyle.FixedSingle;
            _pathBox.TextChanged += delegate { RefreshStatus(); };
            pathCard.Controls.Add(_pathBox);

            _btnDetect = CreateButton("重新扫描", 458, 40, 88, 30, NeutralBtn);
            _btnDetect.Click += delegate { AutoDetectPath(); };
            pathCard.Controls.Add(_btnDetect);

            _btnBrowse = CreateButton("浏览...", 554, 40, 82, 30, NeutralBtn);
            _btnBrowse.Click += delegate { BrowseFolder(); };
            pathCard.Controls.Add(_btnBrowse);

            // 首次默认语言选择卡片
            Panel langCard = CreateCard(24, 204, 652, 56);
            Controls.Add(langCard);

            Label langLbl = new Label();
            langLbl.Text = "首次启动默认语言：";
            langLbl.Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold);
            langLbl.ForeColor = TextColor;
            langLbl.AutoSize = true;
            langLbl.Location = new Point(16, 17);
            langCard.Controls.Add(langLbl);

            _langCombo = new ComboBox();
            _langCombo.Location = new Point(158, 14);
            _langCombo.Size = new Size(270, 28);
            _langCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            _langCombo.BackColor = Color.FromArgb(18, 20, 26);
            _langCombo.ForeColor = TextColor;
            _langCombo.FlatStyle = FlatStyle.Flat;
            _langCombo.Items.Add(new LangOption("简体中文 (zh-CN) - 默认推荐", "zh-CN"));
            _langCombo.Items.Add(new LangOption("繁體中文 (zh-TW)", "zh-TW"));
            _langCombo.Items.Add(new LangOption("自动跟随 Steam 语言", "auto"));
            _langCombo.SelectedIndex = 0;
            langCard.Controls.Add(_langCombo);

            Label langHint = new Label();
            langHint.Text = "进游戏后可在「选项 → 游戏 → 语言」随时切换";
            langHint.Font = new Font("Microsoft YaHei UI", 8.5f);
            langHint.ForeColor = MutedColor;
            langHint.AutoSize = true;
            langHint.Location = new Point(438, 19);
            langCard.Controls.Add(langHint);

            // 状态看板卡片
            Panel statusCard = CreateCard(24, 272, 652, 114);
            Controls.Add(statusCard);

            Label stTitle = new Label();
            stTitle.Text = "当前状态";
            stTitle.Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold);
            stTitle.ForeColor = TextColor;
            stTitle.AutoSize = true;
            stTitle.Location = new Point(16, 14);
            statusCard.Controls.Add(stTitle);

            _statusBadge = new Label();
            _statusBadge.AutoSize = false;
            _statusBadge.Size = new Size(168, 26);
            _statusBadge.Location = new Point(95, 11);
            _statusBadge.TextAlign = ContentAlignment.MiddleCenter;
            _statusBadge.Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold);
            _statusBadge.ForeColor = Color.White;
            statusCard.Controls.Add(_statusBadge);

            _statusDetail = new Label();
            _statusDetail.Location = new Point(16, 44);
            _statusDetail.Size = new Size(620, 62);
            _statusDetail.ForeColor = MutedColor;
            _statusDetail.Font = new Font("Microsoft YaHei UI", 9f);
            statusCard.Controls.Add(_statusDetail);

            // 主操作按钮组
            _btnInstall = CreateButton("一键安装多语言 Mod", 24, 400, 248, 44, AccentGreen);
            _btnInstall.Font = new Font("Microsoft YaHei UI", 10.5f, FontStyle.Bold);
            _btnInstall.Click += delegate { DoInstall(); };
            Controls.Add(_btnInstall);

            _btnUninstall = CreateButton("一键卸载 Mod", 286, 400, 186, 44, AccentRed);
            _btnUninstall.Font = new Font("Microsoft YaHei UI", 10.5f, FontStyle.Bold);
            _btnUninstall.Click += delegate { DoUninstall(); };
            Controls.Add(_btnUninstall);

            _btnLaunch = CreateButton("启动游戏", 486, 400, 190, 44, AccentBlue);
            _btnLaunch.Font = new Font("Microsoft YaHei UI", 10.5f, FontStyle.Bold);
            _btnLaunch.Click += delegate { DoLaunch(); };
            Controls.Add(_btnLaunch);

            // 日志区域
            Label logLbl = new Label();
            logLbl.Text = "运行日志";
            logLbl.Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold);
            logLbl.ForeColor = MutedColor;
            logLbl.AutoSize = true;
            logLbl.Location = new Point(24, 456);
            Controls.Add(logLbl);

            _logBox = new TextBox();
            _logBox.Location = new Point(24, 478);
            _logBox.Size = new Size(652, 108);
            _logBox.Multiline = true;
            _logBox.ReadOnly = true;
            _logBox.ScrollBars = ScrollBars.Vertical;
            _logBox.BackColor = Color.FromArgb(14, 16, 22);
            _logBox.ForeColor = Color.FromArgb(205, 214, 226);
            _logBox.BorderStyle = BorderStyle.FixedSingle;
            _logBox.Font = new Font("Consolas", 9f);
            Controls.Add(_logBox);

            // 底部开源仓库与作者信息栏
            Panel footer = new Panel();
            footer.Location = new Point(0, 594);
            footer.Size = new Size(700, 34);
            footer.BackColor = Color.FromArgb(24, 28, 36);
            Controls.Add(footer);

            Label footerAuthor = new Label();
            footerAuthor.Text = "开源项目 · 作者：kk · GitHub：";
            footerAuthor.Font = new Font("Microsoft YaHei UI", 8.5f);
            footerAuthor.ForeColor = MutedColor;
            footerAuthor.AutoSize = true;
            footerAuthor.Location = new Point(24, 8);
            footer.Controls.Add(footerAuthor);

            LinkLabel repoLink = new LinkLabel();
            repoLink.Text = ModManager.RepoUrl;
            repoLink.Font = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Underline);
            repoLink.LinkColor = Color.FromArgb(100, 181, 246);
            repoLink.ActiveLinkColor = Color.FromArgb(144, 202, 249);
            repoLink.VisitedLinkColor = Color.FromArgb(100, 181, 246);
            repoLink.AutoSize = true;
            repoLink.Location = new Point(200, 8);
            repoLink.LinkClicked += delegate
            {
                try
                {
                    Process.Start(new ProcessStartInfo(ModManager.RepoUrl) { UseShellExecute = true });
                }
                catch (Exception ex)
                {
                    AppendLog("无法打开浏览器：" + ex.Message);
                }
            };
            footer.Controls.Add(repoLink);
        }

        private Panel CreateCard(int x, int y, int w, int h)
        {
            Panel p = new Panel();
            p.Location = new Point(x, y);
            p.Size = new Size(w, h);
            p.BackColor = CardColor;
            p.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen pen = new Pen(BorderColor))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
                }
            };
            return p;
        }

        private Button CreateButton(string text, int x, int y, int w, int h, Color bg)
        {
            Button b = new Button();
            b.Text = text;
            b.Location = new Point(x, y);
            b.Size = new Size(w, h);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.BackColor = bg;
            b.ForeColor = Color.White;
            b.Cursor = Cursors.Hand;
            return b;
        }

        private void AutoDetectPath()
        {
            string detected = SteamDetector.DetectPrimaryGameDir();
            if (!string.IsNullOrEmpty(detected))
            {
                _pathBox.Text = detected;
                AppendLog("自动检测到游戏目录：" + detected);
            }
            else
            {
                AppendLog("未能自动找到游戏目录，请点击「浏览...」手动选择 Buttracers 文件夹。");
            }
            RefreshStatus();
        }

        private void BrowseFolder()
        {
            using (FolderBrowserDialog dlg = new FolderBrowserDialog())
            {
                dlg.Description = "请选择包含 BUTTRACERS.exe 的游戏根目录";
                if (Directory.Exists(_pathBox.Text))
                    dlg.SelectedPath = _pathBox.Text;

                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _pathBox.Text = dlg.SelectedPath;
                    RefreshStatus();
                }
            }
        }

        private void RefreshStatus()
        {
            string dir = _pathBox.Text.Trim();
            ModStatus st = ModManager.GetStatus(dir);

            if (!st.IsValidGameDir)
            {
                _statusBadge.Text = "目录无效";
                _statusBadge.BackColor = Color.FromArgb(140, 75, 45);
                _statusDetail.Text = "未在所选目录中找到 BUTTRACERS.exe。\n请点击「重新扫描」或「浏览...」指定正确的游戏目录。";
                _btnInstall.Enabled = false;
                _btnUninstall.Enabled = false;
                _btnLaunch.Enabled = false;
                return;
            }

            _btnLaunch.Enabled = true;

            if (st.IsModInstalled)
            {
                _statusBadge.Text = string.Format("已安装 v{0} ({1}语种)", st.InstalledVersion, st.LanguageCount);
                _statusBadge.BackColor = AccentGreen;
                _statusDetail.Text = "• 已加载多语言插件：ButtracersLocalization.dll（支持 简体中文 / 繁體中文 / English）\n" +
                                     "• 自动配置动态 SDF 字体（微软雅黑 & 微軟正黑體），游戏内「选项 -> 游戏 -> 语言」可随时切换\n" +
                                     (st.IsGameRunning ? "• 注意：检测到游戏正在运行，安装/卸载前请先关闭游戏。" : "• 状态正常：点击「启动游戏」即可游玩，或点击「一键卸载 Mod」还原纯净原版。");
                _btnInstall.Text = "重新安装 / 更新 Mod";
                _btnInstall.Enabled = true;
                _btnUninstall.Enabled = true;
            }
            else
            {
                _statusBadge.Text = "未安装汉化";
                _statusBadge.BackColor = NeutralBtn;
                _statusDetail.Text = "• 游戏目录校验通过，内置语言包：简体中文 (zh-CN)、繁體中文 (zh-TW)。\n" +
                                     "• 非侵入式挂载（BepInEx 5 x64），不修改游戏任何原版文件，可放 languages/*.json 扩展新语种。\n" +
                                     "• 卸载时将自动清理新增文件，若无其他 Mod 则完全还原为纯净原版目录。";
                _btnInstall.Text = "一键安装多语言 Mod";
                _btnInstall.Enabled = true;
                _btnUninstall.Enabled = st.IsBepInExPresent;
            }
        }

        private void DoInstall()
        {
            string dir = _pathBox.Text.Trim();
            LangOption selected = _langCombo.SelectedItem as LangOption;
            string defaultLang = selected != null ? selected.Code : "zh-CN";

            bool ok = ModManager.Install(dir, defaultLang, AppendLog);
            RefreshStatus();
            if (ok)
            {
                MessageBox.Show(this,
                    "多语言汉化 Mod 安装成功！\n\n支持：简体中文 / 繁體中文 / English\n游戏内可在「选项 → 游戏 → 语言」自由切换。",
                    "安装完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show(this, "安装未完成，请查看下方运行日志。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void DoUninstall()
        {
            string dir = _pathBox.Text.Trim();
            DialogResult ans = MessageBox.Show(this,
                "确定要卸载多语言汉化 Mod 吗？\n\n这不会影响你的任何游戏存档。",
                "确认卸载", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (ans != DialogResult.Yes)
                return;

            bool ok = ModManager.Uninstall(dir, AppendLog);
            RefreshStatus();
            if (ok)
            {
                MessageBox.Show(this, "多语言汉化 Mod 已安全卸载！", "卸载完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show(this, "卸载未完成，请查看下方运行日志。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void DoLaunch()
        {
            string dir = _pathBox.Text.Trim();
            string exe = Path.Combine(dir, "BUTTRACERS.exe");
            if (!File.Exists(exe))
            {
                AppendLog("错误：未找到 BUTTRACERS.exe。");
                return;
            }

            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(exe);
                psi.WorkingDirectory = dir;
                Process.Start(psi);
                AppendLog("已启动游戏：BUTTRACERS.exe");
            }
            catch (Exception ex)
            {
                AppendLog("启动游戏失败：" + ex.Message);
            }
        }

        private void AppendLog(string msg)
        {
            string line = string.Format("[{0}] {1}{2}", DateTime.Now.ToString("HH:mm:ss"), msg, Environment.NewLine);
            _logBox.AppendText(line);
        }
    }
}
