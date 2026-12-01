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

        private static readonly SerilogSettingsWinFormsJsonSerializerContext SerializerContext = new SerilogSettingsWinFormsJsonSerializerContext(SerializerOptions);
        private SerilogSettings Settings => UserSettingsManager.UserSettings.Settings;

        public SerilogUCSettings()
        {
            InitializeComponent();
        }

        private void BtnSaveClick(object sender, EventArgs e)
        {
            SaveSettings();
        }

        public void SaveSettings()
        {
            Settings.SupportFormats = txtbSupportedFiles.Text.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).ToList();
            Settings.Directory = txtbDirectory.Text;
            Settings.FileOpenDialogFilters = txtbOpenFileFilters.Text;
            Settings.IgnoredAttributes = lstbIgnoreColumn.Items.Count > 0 ? lstbIgnoreColumn.Items.Cast<string>().ToList() : new List<string>();
            Settings.FileFormatDetection = rbDetectionModeAutomatic.Checked
                ? FileFormatDetection.Automatic
                : FileFormatDetection.Manual;
            if (rbtnReset.Checked)
            {
                Settings.Format = FileFormat.Unknown;
                rtxtExample.Text = string.Empty;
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

        private void BtnExportSettingsClick(object sender, EventArgs e)
        {
            SaveFileDialog saveFileDialog = new SaveFileDialog
            {
                Filter = "Analogy Serilog Settings (*.serilogsettings)|*.serilogsettings",
                Title = @"Export settings",
            };

            if (saveFileDialog.ShowDialog(this) == DialogResult.OK)
            {
                SaveSettings();
                try
                {
                    File.WriteAllText(saveFileDialog.FileName, JsonSerializer.Serialize(Settings, SerializerContext.SerilogSettings));
                    MessageBox.Show("File Saved", @"Export settings", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error Export: " + ex.Message, @"Error Saving file", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void BtnImportClick(object sender, EventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog
            {
                Filter = "Analogy Serilog Settings (*.Json)|*.json",
                Title = @"Import Serilog settings",
                Multiselect = true,
            };

            if (openFileDialog.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    var json = File.ReadAllText(openFileDialog.FileName);
                    SerilogSettings settings = JsonSerializer.Deserialize(json, SerializerContext.SerilogSettings) ?? new SerilogSettings();
                    LoadSettings(settings);
                    MessageBox.Show("File Imported. Save settings if desired", @"Import settings", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error Import: " + ex.Message, @"Error Import file", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void LoadSettings(SerilogSettings logSettings)
        {
            if (logSettings.UseApplicationFolderForSettings)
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
            rbtnCLEF.Checked = logSettings.Format == FileFormat.CompactJsonFormatPerLine;
            rbtnJsonPerLine.Checked = logSettings.Format == FileFormat.JsonFormatPerLine;
            rbtnCompactJsonFile.Checked = logSettings.Format == FileFormat.CompactJsonFormatPerFile;
            rbtnJsonFile.Checked = logSettings.Format == FileFormat.JsonFormatFile;
            rbtnReset.Checked = logSettings.Format == FileFormat.Unknown;
            rbDetectionModeAutomatic.Checked = logSettings.FileFormatDetection == FileFormatDetection.Automatic;
            rbDetectionModeManual.Checked = logSettings.FileFormatDetection == FileFormatDetection.Manual;
        }

        private void BtnOpenFolderClick(object sender, EventArgs e)
        {
            using FolderBrowserDialog folderBrowserDialog = new FolderBrowserDialog();
            DialogResult result = folderBrowserDialog.ShowDialog();
            if (result == DialogResult.OK && !string.IsNullOrWhiteSpace(folderBrowserDialog.SelectedPath))
            {
                txtbDirectory.Text = folderBrowserDialog.SelectedPath;
            }
        }

        private void SerilogUCSettingsLoad(object sender, EventArgs e)
        {
            LoadSettings(UserSettingsManager.UserSettings.Settings);
        }

        private void BtnTestFilterClick(object sender, EventArgs e)
        {
            try
            {
                OpenFileDialog openFileDialog = new OpenFileDialog
                {
                    Filter = txtbOpenFileFilters.Text,
                    Title = @"Test Open Files",
                    Multiselect = true,
                };
                openFileDialog.ShowDialog(this);
            }
            catch (Exception exception)
            {
                MessageBox.Show($"Incorrect filter: {exception.Message}", "Invalid filter text", MessageBoxButtons.OK);
            }
        }

        private void BtnIgnoreColumnClick(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtbIgnoreColumn.Text))
            {
                return;
            }

            lstbIgnoreColumn.Items.Add(txtbIgnoreColumn.Text);
        }

        private void BtnDeleteIgnoreColumnClick(object sender, EventArgs e)
        {
            if (lstbIgnoreColumn.SelectedItem is string)
            {
                lstbIgnoreColumn.Items.Remove(lstbIgnoreColumn.SelectedItem);
            }
        }
    }
}