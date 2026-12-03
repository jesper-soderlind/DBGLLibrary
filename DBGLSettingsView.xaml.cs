
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Playnite.SDK;
using Playnite.SDK.Models;
using System.Windows.Forms;

namespace DBGLLibrary
{
    public partial class DBGLSettingsView : System.Windows.Controls.UserControl
    {
        private readonly IPlayniteAPI api;
        private bool initializing;

        private DBGLSettings Settings =>
            DataContext as DBGLSettings;

        public DBGLSettingsView(IPlayniteAPI api)
        {
            InitializeComponent();

            this.api = api;

            Loaded += View_Loaded;
        }

        private void View_Loaded(object sender, RoutedEventArgs e)
        {
            if (Settings == null)
                return;

            initializing = true;

            DBGLDirectoryBox.Text = Settings.DBGLDirectory;

            var emulators = api.Database.Emulators
                .OrderBy(x => x.Name)
                .ToList();

            EmulatorBox.ItemsSource = emulators;

            var selected = emulators.FirstOrDefault(
                x => x.Id == Settings.EmulatorId);

            EmulatorBox.SelectedItem = selected;

            if (selected != null)
                LoadProfiles(selected, Settings.EmulatorProfileId);

            initializing = false;
        }

        private void LoadProfiles(
            Emulator emulator, string selectedProfileId)
        {
            var profiles = emulator.AllProfiles
                .OrderBy(x => x.Name)
                .ToList();

            ProfileBox.ItemsSource = profiles;

            ProfileBox.SelectedItem = profiles.FirstOrDefault(
                x => x.Id == selectedProfileId);
        }

        private void EmulatorBox_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            if (initializing || Settings == null)
                return;

            var emulator = EmulatorBox.SelectedItem as Emulator;

            ProfileBox.ItemsSource = null;

            if (emulator == null)
                return;

            Settings.EmulatorId = emulator.Id;

            LoadProfiles(emulator, null);

            Settings.EmulatorProfileId = "";
        }

        private void ProfileBox_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            if (initializing || Settings == null)
                return;

            var profile = ProfileBox.SelectedItem as EmulatorProfile;

            if (profile != null)
                Settings.EmulatorProfileId = profile.Id;
        }

        private void DBGLDirectoryBox_TextChanged(
            object sender, TextChangedEventArgs e)
        {
            if (!initializing && Settings != null)
                Settings.DBGLDirectory = DBGLDirectoryBox.Text;
        }

        private void BrowseDBGL_Click(
            object sender, RoutedEventArgs e)
        {
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description =
                    ResourceProvider.GetString(
                        "LOCDBGLLibrarySettingsBrowseDialog");

                if (dialog.ShowDialog() ==
                    System.Windows.Forms.DialogResult.OK)
                {
                    DBGLDirectoryBox.Text = dialog.SelectedPath;

                    if (Settings != null)
                        Settings.DBGLDirectory = dialog.SelectedPath;
                }
            }
        }
    }
}
