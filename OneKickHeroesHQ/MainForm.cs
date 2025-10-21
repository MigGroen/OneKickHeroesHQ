using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace OneKickHeroesHQ
{
    // Model representing a hero
    public class Hero
    {
        public string HeroID { get; set; } = "";
        public string Name { get; set; } = "";
        public int Age { get; set; }
        public string Superpower { get; set; } = "";
        public int ExamScore { get; set; }
        public string Rank { get; set; } = "";
        public string ThreatLevel { get; set; } = "";
    }

    public partial class MainForm : Form
    {
        private BindingList<Hero> heroes = new BindingList<Hero>();

        private readonly string dataFile;
        private readonly string summaryFile;
        private const string HeaderLine = "HeroID,Name,Age,Superpower,ExamScore,Rank,ThreatLevel";

        private readonly bool autoGitCommit = false;

        // UI controls
        private DataGridView dgv;
        private TextBox txtID, txtName, txtAge, txtPower, txtScore, txtSearch;

        // Summary controls (explicit textbox/label per rubric)
        private TextBox txtTotal, txtAvgAge, txtAvgScore, txtSCount, txtACount, txtBCount, txtCCount;
        private Button btnAdd, btnUpdate, btnDelete, btnSearch, btnReload, btnReport;
        private Label lblSummaryFull; // full textual summary

        public MainForm()
        {
            var appDir = AppDomain.CurrentDomain.BaseDirectory;
            dataFile = Path.Combine(appDir, "superheroes.txt");
            summaryFile = Path.Combine(appDir, "summary.txt");

            InitializeComponent();
            LoadHeroesFromFile();
            BindGrid();
            UpdateSummaryDisplay();
        }

        private void InitializeComponent()
        {
            this.Text = "One Kick Heroes HQ — Superhero Database System (Project 2025)";
            this.Width = 1100;
            this.Height = 720;
            this.StartPosition = FormStartPosition.CenterScreen;

            dgv = new DataGridView { Left = 10, Top = 10, Width = 680, Height = 660, ReadOnly = true, AutoGenerateColumns = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect };
            dgv.MultiSelect = false;
            dgv.AllowUserToAddRows = false;

            dgv.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Hero ID", DataPropertyName = "HeroID", Width = 80 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Name", DataPropertyName = "Name", Width = 160 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Age", DataPropertyName = "Age", Width = 50 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Superpower", DataPropertyName = "Superpower", Width = 150 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Exam Score", DataPropertyName = "ExamScore", Width = 80 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Rank", DataPropertyName = "Rank", Width = 80 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Threat Level", DataPropertyName = "ThreatLevel", Width = 220 });

            dgv.CellClick += Dgv_CellClick;
            this.Controls.Add(dgv);

            int left = 700;
            int top = 10;
            int labelWidth = 120;
            int controlWidth = 320;
            int gap = 34;

            // Input controls for add/update
            this.Controls.Add(new Label { Left = left, Top = top + 6, Width = labelWidth, Text = "Hero ID:" });
            txtID = new TextBox { Left = left + labelWidth, Top = top, Width = controlWidth }; top += gap;
            this.Controls.Add(txtID);

            this.Controls.Add(new Label { Left = left, Top = top + 6, Width = labelWidth, Text = "Name:" });
            txtName = new TextBox { Left = left + labelWidth, Top = top, Width = controlWidth }; top += gap;
            this.Controls.Add(txtName);

            this.Controls.Add(new Label { Left = left, Top = top + 6, Width = labelWidth, Text = "Age:" });
            txtAge = new TextBox { Left = left + labelWidth, Top = top, Width = 80 }; // numeric-like
            this.Controls.Add(txtAge);
            top += gap;

            this.Controls.Add(new Label { Left = left, Top = top + 6, Width = labelWidth, Text = "Superpower:" });
            txtPower = new TextBox { Left = left + labelWidth, Top = top, Width = controlWidth }; top += gap;
            this.Controls.Add(txtPower);

            this.Controls.Add(new Label { Left = left, Top = top + 6, Width = labelWidth, Text = "Exam Score (0-100):" });
            txtScore = new TextBox { Left = left + labelWidth, Top = top, Width = 80 }; top += gap;
            this.Controls.Add(txtScore);

            // Buttons for actions
            btnAdd = new Button { Left = left, Top = top, Width = 150, Height = 30, Text = "Add New Hero" };
            btnAdd.Click += BtnAdd_Click;
            this.Controls.Add(btnAdd);

            btnUpdate = new Button { Left = left + 160, Top = top, Width = 150, Height = 30, Text = "Update Hero" };
            btnUpdate.Click += BtnUpdate_Click;
            this.Controls.Add(btnUpdate);
            top += gap;

            btnDelete = new Button { Left = left, Top = top, Width = 150, Height = 30, Text = "Delete Selected" };
            btnDelete.Click += BtnDelete_Click;
            this.Controls.Add(btnDelete);

            btnReload = new Button { Left = left + 160, Top = top, Width = 150, Height = 30, Text = "Reload Data" };
            btnReload.Click += BtnReload_Click;
            this.Controls.Add(btnReload);
            top += gap + 6;

            // Search
            this.Controls.Add(new Label { Left = left, Top = top + 6, Width = labelWidth, Text = "Search by Hero ID:" });
            txtSearch = new TextBox { Left = left + labelWidth, Top = top, Width = 120 };
            this.Controls.Add(txtSearch);
            btnSearch = new Button { Left = left + labelWidth + 130, Top = top, Width = 150, Height = 28, Text = "Search & Edit" };
            btnSearch.Click += BtnSearch_Click;
            this.Controls.Add(btnSearch);
            top += gap;

            // Report generation
            btnReport = new Button { Left = left, Top = top, Width = 320, Height = 36, Text = "Generate Summary Report" };
            btnReport.Click += BtnReport_Click;
            this.Controls.Add(btnReport);
            top += gap + 6;

            // Summary explicit fields (per rubric)
            int sleft = left;
            int stop = top;
            int smallW = 80;
            this.Controls.Add(new Label { Left = sleft, Top = stop + 6, Width = labelWidth, Text = "Total Heroes:" });
            txtTotal = new TextBox { Left = sleft + labelWidth, Top = stop, Width = smallW, ReadOnly = true }; stop += gap;
            this.Controls.Add(txtTotal);

            this.Controls.Add(new Label { Left = sleft, Top = stop + 6, Width = labelWidth, Text = "Average Age:" });
            txtAvgAge = new TextBox { Left = sleft + labelWidth, Top = stop, Width = smallW, ReadOnly = true }; stop += gap;
            this.Controls.Add(txtAvgAge);

            this.Controls.Add(new Label { Left = sleft, Top = stop + 6, Width = labelWidth, Text = "Average Exam Score:" });
            txtAvgScore = new TextBox { Left = sleft + labelWidth, Top = stop, Width = smallW, ReadOnly = true }; stop += gap;
            this.Controls.Add(txtAvgScore);

            this.Controls.Add(new Label { Left = sleft, Top = stop + 6, Width = labelWidth, Text = "S-Rank Count:" });
            txtSCount = new TextBox { Left = sleft + labelWidth, Top = stop, Width = smallW, ReadOnly = true }; stop += gap;
            this.Controls.Add(txtSCount);

            this.Controls.Add(new Label { Left = sleft, Top = stop + 6, Width = labelWidth, Text = "A-Rank Count:" });
            txtACount = new TextBox { Left = sleft + labelWidth, Top = stop, Width = smallW, ReadOnly = true }; stop += gap;
            this.Controls.Add(txtACount);

            this.Controls.Add(new Label { Left = sleft, Top = stop + 6, Width = labelWidth, Text = "B-Rank Count:" });
            txtBCount = new TextBox { Left = sleft + labelWidth, Top = stop, Width = smallW, ReadOnly = true }; stop += gap;
            this.Controls.Add(txtBCount);

            this.Controls.Add(new Label { Left = sleft, Top = stop + 6, Width = labelWidth, Text = "C-Rank Count:" });
            txtCCount = new TextBox { Left = sleft + labelWidth, Top = stop, Width = smallW, ReadOnly = true }; stop += gap;
            this.Controls.Add(txtCCount);

            // Full summary box for additional context
            lblSummaryFull = new Label { Left = left, Top = stop + 20, Width = controlWidth, Height = 180, BorderStyle = BorderStyle.FixedSingle, AutoSize = false };
            this.Controls.Add(lblSummaryFull);
        }

        private void MainForm_Load(object sender, EventArgs e)
        {
        
        }

        #region Events
        private void Dgv_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && e.RowIndex < heroes.Count)
            {
                var h = heroes[e.RowIndex];
                FillFieldsFromHero(h);
            }
        }

        private void BtnAdd_Click(object sender, EventArgs e)
        {
            try
            {
                var hero = CreateHeroFromInputs();
                if (heroes.Any(h => string.Equals(h.HeroID, hero.HeroID, StringComparison.OrdinalIgnoreCase)))
                {
                    MessageBox.Show("Hero with same ID already exists. Use Update or choose a unique ID.", "Duplicate ID", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                CalculateRankAndThreat(hero);
                heroes.Add(hero);
                SaveAllHeroesToFile();

                // Optionally auto-create a git commit (local only). See security note in code.
                if (autoGitCommit)
                    TryAutoGitCommit($"Data: Added hero {hero.HeroID} - {hero.Name}");

                MessageBox.Show("Hero added successfully.", "Added", MessageBoxButtons.OK, MessageBoxIcon.Information);
                BindGrid(); // ensure sorted binding
                UpdateSummaryDisplay();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error adding hero: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnUpdate_Click(object sender, EventArgs e)
        {
            try
            {
                var edited = CreateHeroFromInputs();
                var existing = heroes.FirstOrDefault(h => string.Equals(h.HeroID, edited.HeroID, StringComparison.OrdinalIgnoreCase));
                if (existing == null)
                {
                    MessageBox.Show("No hero found with that ID. Use Add to create a new hero or ensure ID is correct.", "Not found", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                CalculateRankAndThreat(edited);
                existing.Name = edited.Name;
                existing.Age = edited.Age;
                existing.Superpower = edited.Superpower;
                existing.ExamScore = edited.ExamScore;
                existing.Rank = edited.Rank;
                existing.ThreatLevel = edited.ThreatLevel;

                SaveAllHeroesToFile();

                if (autoGitCommit)
                    TryAutoGitCommit($"Data: Updated hero {edited.HeroID} - {edited.Name} (score {edited.ExamScore})");

                MessageBox.Show("Hero updated successfully.", "Updated", MessageBoxButtons.OK, MessageBoxIcon.Information);
                BindGrid();
                UpdateSummaryDisplay();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error updating hero: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            try
            {
                if (dgv.CurrentRow == null)
                {
                    MessageBox.Show("Please select a hero in the grid to delete.", "No selection", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                var hero = dgv.CurrentRow.DataBoundItem as Hero;
                if (hero == null) return;

                var ok = MessageBox.Show($"Delete hero {hero.HeroID} - {hero.Name} ? This will remove the record from file.", "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (ok == DialogResult.Yes)
                {
                    heroes.Remove(hero);
                    SaveAllHeroesToFile();

                    if (autoGitCommit)
                        TryAutoGitCommit($"Data: Deleted hero {hero.HeroID} - {hero.Name}");

                    MessageBox.Show("Hero deleted.", "Deleted", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    BindGrid();
                    UpdateSummaryDisplay();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error deleting hero: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnSearch_Click(object sender, EventArgs e)
        {
            var id = txtSearch.Text.Trim();
            if (string.IsNullOrEmpty(id))
            {
                MessageBox.Show("Enter Hero ID to search.", "Input Required", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var found = heroes.FirstOrDefault(h => string.Equals(h.HeroID, id, StringComparison.OrdinalIgnoreCase));
            if (found == null)
            {
                MessageBox.Show("Hero not found.", "Not found", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            var idx = heroes.IndexOf(found);
            if (idx >= 0)
            {
                dgv.ClearSelection();
                dgv.Rows[idx].Selected = true;
                dgv.FirstDisplayedScrollingRowIndex = idx;
                FillFieldsFromHero(found);
            }
        }

        private void BtnReload_Click(object sender, EventArgs e)
        {
            LoadHeroesFromFile();
            BindGrid();
            UpdateSummaryDisplay();
            MessageBox.Show("Data reloaded from file.", "Reloaded", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnReport_Click(object sender, EventArgs e)
        {
            try
            {
                var summary = GenerateSummary();
                SaveSummaryToFile(summary);

                if (autoGitCommit)
                    TryAutoGitCommit($"Data: Generated summary report {DateTime.Now:yyyy-MM-dd}");

                MessageBox.Show("Summary generated and saved to summary.txt.", "Report Generated", MessageBoxButtons.OK, MessageBoxIcon.Information);
                UpdateSummaryDisplay();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error generating report: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        #endregion

        #region Data & File IO

        private void BindGrid()
        {
            heroes = new BindingList<Hero>(heroes.OrderBy(h => h.HeroID, StringComparer.OrdinalIgnoreCase).ToList());
            dgv.DataSource = heroes;
        }

        private void LoadHeroesFromFile()
        {
            heroes.Clear();
            try
            {
                if (!File.Exists(dataFile))
                {
                    File.WriteAllText(dataFile, HeaderLine + Environment.NewLine, Encoding.UTF8);
                    return;
                }
                var lines = File.ReadAllLines(dataFile, Encoding.UTF8);
                foreach (var line in lines.Skip(1))
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    var parts = ParseCsvLine(line);
                    if (parts.Length < 5) continue;
                    var hero = new Hero
                    {
                        HeroID = parts.ElementAtOrDefault(0) ?? "",
                        Name = parts.ElementAtOrDefault(1) ?? "",
                        Age = int.TryParse(parts.ElementAtOrDefault(2), out var a) ? a : 0,
                        Superpower = parts.ElementAtOrDefault(3) ?? "",
                        ExamScore = int.TryParse(parts.ElementAtOrDefault(4), out var s) ? s : 0
                    };
                    // Always recalc to match rules
                    CalculateRankAndThreat(hero);
                    heroes.Add(hero);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error reading data file: " + ex.Message, "File Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SaveAllHeroesToFile()
        {
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine(HeaderLine);
                foreach (var h in heroes)
                {
                    var line = ToCsv(new string[] {
                        h.HeroID, h.Name, h.Age.ToString(), h.Superpower, h.ExamScore.ToString(), h.Rank, h.ThreatLevel
                    });
                    sb.AppendLine(line);
                }
                File.WriteAllText(dataFile, sb.ToString(), Encoding.UTF8);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error saving data file: " + ex.Message, "File Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SaveSummaryToFile(string summary)
        {
            try
            {
                File.WriteAllText(summaryFile, summary, Encoding.UTF8);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error writing summary file: " + ex.Message, "File Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        #endregion

        #region Helpers & Business Logic

        private Hero CreateHeroFromInputs()
        {
            var id = txtID.Text.Trim();
            if (string.IsNullOrEmpty(id)) throw new Exception("Hero ID is required.");

            var name = txtName.Text.Trim();
            if (string.IsNullOrEmpty(name)) throw new Exception("Name is required.");

            if (!int.TryParse(txtAge.Text.Trim(), out var age))
                throw new Exception("Age must be an integer.");
            if (age < 0 || age > 150) throw new Exception("Age must be between 0 and 150.");

            var power = txtPower.Text.Trim();
            if (string.IsNullOrEmpty(power)) power = "(None)";

            if (!int.TryParse(txtScore.Text.Trim(), out var score))
                throw new Exception("Exam Score must be an integer between 0 and 100.");
            if (score < 0 || score > 100) throw new Exception("Exam Score must be between 0 and 100.");

            return new Hero
            {
                HeroID = id,
                Name = name,
                Age = age,
                Superpower = power,
                ExamScore = score
            };
        }

        private void FillFieldsFromHero(Hero h)
        {
            txtID.Text = h.HeroID;
            txtName.Text = h.Name;
            txtAge.Text = h.Age.ToString();
            txtPower.Text = h.Superpower;
            txtScore.Text = h.ExamScore.ToString();
        }

        private void CalculateRankAndThreat(Hero h)
        {
            var score = h.ExamScore;
            if (score >= 81 && score <= 100)
            {
                h.Rank = "S-Rank";
                h.ThreatLevel = "Finals Week (threat to the entire academy)";
            }
            else if (score >= 61 && score <= 80)
            {
                h.Rank = "A-Rank";
                h.ThreatLevel = "Midterm Madness (threat to a department)";
            }
            else if (score >= 41 && score <= 60)
            {
                h.Rank = "B-Rank";
                h.ThreatLevel = "Group Project Gone Wrong (threat to a study group)";
            }
            else
            {
                h.Rank = "C-Rank";
                h.ThreatLevel = "Pop Quiz (potential threat to an individual student)";
            }
        }

        private string GenerateSummary()
        {
            var total = heroes.Count;
            var avgAge = total > 0 ? heroes.Average(h => h.Age) : 0.0;
            var avgScore = total > 0 ? heroes.Average(h => h.ExamScore) : 0.0;
            var sCount = heroes.Count(h => h.Rank == "S-Rank");
            var aCount = heroes.Count(h => h.Rank == "A-Rank");
            var bCount = heroes.Count(h => h.Rank == "B-Rank");
            var cCount = heroes.Count(h => h.Rank == "C-Rank");

            var sb = new StringBuilder();
            sb.AppendLine("One Kick Heroes Academy — Summary Report");
            sb.AppendLine($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine();
            sb.AppendLine($"Total Heroes: {total}");
            sb.AppendLine($"Average Age: {avgAge:F2}");
            sb.AppendLine($"Average Exam Score: {avgScore:F2}");
            sb.AppendLine();
            sb.AppendLine($"Rank counts:");
            sb.AppendLine($"  S-Rank: {sCount}");
            sb.AppendLine($"  A-Rank: {aCount}");
            sb.AppendLine($"  B-Rank: {bCount}");
            sb.AppendLine($"  C-Rank: {cCount}");
            sb.AppendLine();
            sb.AppendLine("Notes:");
            sb.AppendLine("S-Rank: Finals Week (threat to the entire academy)");
            sb.AppendLine("A-Rank: Midterm Madness (threat to a department)");
            sb.AppendLine("B-Rank: Group Project Gone Wrong (threat to a study group)");
            sb.AppendLine("C-Rank: Pop Quiz (potential threat to an individual student)");

            // Populate explicit summary textboxes for grading
            txtTotal.Text = total.ToString();
            txtAvgAge.Text = avgAge.ToString("F2");
            txtAvgScore.Text = avgScore.ToString("F2");
            txtSCount.Text = sCount.ToString();
            txtACount.Text = aCount.ToString();
            txtBCount.Text = bCount.ToString();
            txtCCount.Text = cCount.ToString();

            lblSummaryFull.Text = sb.ToString();
            return sb.ToString();
        }

        private void UpdateSummaryDisplay()
        {
            GenerateSummary(); // fills textboxes + label
        }

        #endregion

        #region CSV utilities

        private string ToCsv(IEnumerable<string> columns)
        {
            return string.Join(",", columns.Select(col =>
            {
                if (col == null) col = "";
                if (col.Contains(",") || col.Contains("\"") || col.Contains("\n") || col.Contains("\r"))
                {
                    return $"\"{col.Replace("\"", "\"\"")}\"";
                }
                return col;
            }));
        }

        private string[] ParseCsvLine(string line)
        {
            var list = new List<string>();
            bool inQuotes = false;
            var cur = new StringBuilder();
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '"')
                {
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        cur.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = !inQuotes;
                    }
                }
                else if (c == ',' && !inQuotes)
                {
                    list.Add(cur.ToString());
                    cur.Clear();
                }
                else
                {
                    cur.Append(c);
                }
            }
            list.Add(cur.ToString());
            return list.ToArray();
        }

        #endregion

        #region Optional Git helper (local commits only)

        /// <summary>
        /// Attempts to run local git commands: git add <files> && git commit -m <message>
        /// This helper will only work if git is installed and available on PATH.
        /// It is intentionally lightweight and does NOT push to remotes.
        /// Keep autoGitCommit=false by default and use manual git in terminal for predictable behavior.
        /// </summary>
        private void TryAutoGitCommit(string message)
        {
            try
            {
                // Only run if enabled in code
                if (!autoGitCommit) return;

                // The folder where the application is running is where we expect the .git directory (project root)
                var workDir = AppDomain.CurrentDomain.BaseDirectory;

                // Stage the data file and summary file if present
                var filesToAdd = new List<string>();
                if (File.Exists(dataFile)) filesToAdd.Add($"\"{dataFile}\"");
                if (File.Exists(summaryFile)) filesToAdd.Add($"\"{summaryFile}\"");

                if (filesToAdd.Count == 0) return;

                // git add files
                var addArgs = $"add {string.Join(" ", filesToAdd)}";
                RunGitCommand(addArgs, workDir);

                // git commit -m "message"
                var safeMessage = message.Replace("\"", "\\\"");
                var commitArgs = $"commit -m \"{safeMessage}\"";
                RunGitCommand(commitArgs, workDir);
            }
            catch
            {
                // Don't throw to the UI; git helper is optional
            }
        }

        private void RunGitCommand(string args, string workingDirectory)
        {
            var psi = new ProcessStartInfo
            {
                FileName = "git",
                Arguments = args,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                WorkingDirectory = workingDirectory
            };

            var proc = Process.Start(psi);
            if (proc != null)
            {
                try
                {
                    proc.WaitForExit(5000); // small timeout
                }
                finally
                {
                    proc.Dispose();
                }
            }

            // small timeout
            // You can capture output for logs: proc.StandardOutput.ReadToEnd()
            // but avoid showing to user in this lightweight helper.
        }

        #endregion
    }
}
