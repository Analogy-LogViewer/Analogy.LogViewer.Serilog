using Analogy.LogViewer.Serilog.DataTypes;
using Analogy.LogViewer.Serilog.Managers;
using Analogy.LogViewer.Serilog.WinForms.Properties;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Forms;

namespace Analogy.LogViewer.Serilog
{
    public partial class SerilogUCSettings : UserControl
    {
        private static readonly JsonSerializerOptions SerializerOptions = new JsonSerializerOptions
        {
            AllowTrailingCommas = true,
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
        };

        private SerilogSettings Settings => UserSettingsManager.UserSettings.Settings;
        public SerilogUCSettings()
        {
            InitializeComponent();
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            SaveSettings();
        }
        public void SaveSettings()
        {
#if NETCOREAPP3_1 || NET
            Settings.SupportFormats = txtbSupportedFiles.Text.Split(";", StringSplitOptions.RemoveEmptyEntries).ToList();
#else
            Settings.SupportFormats = txtbSupportedFiles.Text.Split(new[] { ";" }, StringSplitOptions.RemoveEmptyEntries).ToList();
#endif
            Settings.Directory = txtbDirectory.Text;
            Settings.FileOpenDialogFilters = txtbOpenFileFilters.Text;
            Settings.SupportFormats = txtbSupportedFiles.Text.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).ToList();
            Settings.IgnoredAttributes = lstbIgnoreColumn.Items.Count > 0 ? lstbIgnoreColumn.Items.Cast<string>().ToList() : new List<string>();
            Settings.FileFormatDetection = rbDetectionModeAutomatic.Checked
                ? FileFormatDetection.Automatic
                : FileFormatDetection.Manual;
            if (rbtnReset.Checked)
            {
                Settings.Format = FileFormat.Unknown;
                rtxtExample.Text = "";
            }
            else if (rbtnCLEF.Checked)
            {
                Settings.Format = FileFormat.CompactJsonFormatPerLine;
                rtxtExample.Text = Resources.CompactJsonFormatPerLine;
            }
            else if (rbtnJsonPerLine.Checked)
            {
                Settings.Format = FileFormat.JsonFormatPerLine;
                rtxtExample.Text = Resources.JsonFormatPerLine;
            }
            else if (rbtnCompactJsonFile.Checked)
            {
                Settings.Format = FileFormat.CompactJsonFormatPerFile;
                rtxtExample.Text = Resources.CompactJsonFormatPerFile;
            }
            else if (rbtnJsonFile.Checked)
            {
                Settings.Format = FileFormat.JsonFormatFile;
                rtxtExample.Text = Resources.JsonFormatFile;
            }

            Settings.UseApplicationFolderForSettings = rbtnApplicationFolder.Checked;
            UserSettingsManager.UserSettings.Save();
        }

        private void btnExportSettings_Click(object sender, EventArgs e)
        {
            SaveFileDialog saveFileDialog = new SaveFileDialog();
            saveFileDialog.Filter = "Analogy Serilog Settings (*.serilogsettings)|*.serilogsettings";
            saveFileDialog.Title = @"Export settings";

            if (saveFileDialog.ShowDialog(this) == DialogResult.OK)
            {
                SaveSettings();
                try
                {
                    File.WriteAllText(saveFileDialog.FileName, JsonSerializer.Serialize(Settings, SerializerOptions));
                    MessageBox.Show("File Saved", @"Export settings", MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error Export: " + ex.Message, @"Error Saving file", MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }
        }

        private void btnImport_Click(object sender, EventArgs e)
        {
            OpenFileDialog openFileDialog1 = new OpenFileDialog();
            openFileDialog1.Filter = "Analogy Serilog Settings (*.Json)|*.json";
            openFileDialog1.Title = @"Import Serilog settings";
            openFileDialog1.Multiselect = true;
            if (openFileDialog1.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    var json = File.ReadAllText(openFileDialog1.FileName);
                    SerilogSettings settings = JsonSerializer.Deserialize<SerilogSettings>(json, SerializerOptions) ?? new SerilogSettings();
                    LoadSettings(settings);
                    MessageBox.Show("File Imported. Save settings if desired", @"Import settings", MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error Import: " + ex.Message, @"Error Import file", MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }
        }

        private void LoadSettings(SerilogSettings logSettings)
        {
            if (Settings.UseApplicationFolderForSettings)
            {
                rbtnApplicationFolder.Checked = true;
            }
            else
            {
                rbtnPerUser.Checked = true;
            }
            txtbDirectory.Text = logSettings.Directory;
            txtbOpenFileFilters.Text = logSettings.FileOpenDialogFilters;
            txtbSupportedFiles.Text = string.Join(";", logSettings.SupportFormats.ToList());
            lstbIgnoreColumn.Items.Clear();
            lstbIgnoreColumn.Items.AddRange(logSettings.IgnoredAttributes.ToArray());
            rbtnCLEF.Checked = Settings.Format == FileFormat.CompactJsonFormatPerLine;
            rbtnJsonPerLine.Checked = Settings.Format == FileFormat.JsonFormatPerLine;
            rbtnCompactJsonFile.Checked = Settings.Format == FileFormat.CompactJsonFormatPerFile;
            rbtnJsonFile.Checked = Settings.Format == FileFormat.JsonFormatFile;
            rbtnReset.Checked = Settings.Format == FileFormat.Unknown;
            rbDetectionModeAutomatic.Checked = Settings.FileFormatDetection == FileFormatDetection.Automatic;
            rbDetectionModeManual.Checked = Settings.FileFormatDetection == FileFormatDetection.Manual;
        }

        private void btnOpenFolder_Click(object sender, EventArgs e)
        {
            using (var fbd = new FolderBrowserDialog())
            {
                DialogResult result = fbd.ShowDialog();

                if (result == DialogResult.OK && !string.IsNullOrWhiteSpace(fbd.SelectedPath))
                {
                    txtbDirectory.Text = fbd.SelectedPath;
                }
            }
        }

        private void SerilogUCSettings_Load(object sender, EventArgs e)
        {
            LoadSettings(UserSettingsManager.UserSettings.Settings);
        }

        private void btnTestFilter_Click(object sender, EventArgs e)
        {
            try
            {
                OpenFileDialog openFileDialog1 = new OpenFileDialog
                {
                    Filter = txtbOpenFileFilters.Text,
                    Title = @"Test Open Files",
                    Multiselect = true,
                };
                openFileDialog1.ShowDialog(this);
            }
            catch (Exception exception)
            {
                MessageBox.Show($"Incorrect filter: {exception.Message}", "Invalid filter text", MessageBoxButtons.OK);
            }
        }

        private void btnIgnoreColumn_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtbIgnoreColumn.Text))
            {
                return;
            }

            lstbIgnoreColumn.Items.Add(txtbIgnoreColumn.Text);
        }

        private void btnDeleteIgnoreColumn_Click(object sender, EventArgs e)
        {
            if (lstbIgnoreColumn.SelectedItem is string ignore)
            {
                lstbIgnoreColumn.Items.Remove(lstbIgnoreColumn.SelectedItem);
            }
        }
    }
}