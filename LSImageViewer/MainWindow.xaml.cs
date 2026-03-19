using Microsoft.Win32;
using NAudio.Wave;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;

namespace SimpleImageViewer
{
    /*
* Title:   DandD_Demo
* Author:  Kelvin Clements
* Date:    22-Feb-2026
* Purpose: Change program to allow text and sound added to the images.
*
* LOG ------------------------------------------------------
* DD/MMM/YYYY   Comments ....................................
* ----------------------------------------------------------
* 22-Feb-2026 - Project started
*             - Copied over the code from IAmTimCorey - Build A Full-Screen Photo Utility App in .NET 10
*             - https://youtu.be/ErQ5AITaf2Y?si=RCZY-atc4VgJHOvx
* 23-Feb-2026 - Tried to add text to the image in the Title/Subject/Comment propertie fields.
* 25-Feb-2026 - Changed tactic, created n .ini file per image, and added the description to that.
* 02-Mar-2026 - Change my mind, Removed .ini file and added a .txt file instead.
* 03-Mar-2026 - Add in Audio Recording and Playback, using NAudio.
* 10-Mar-2026 - Added the ability to play the sound when the image is loaded, and stop it when the image is changed.
*             - Added FontAwesome icons to the buttons, and changed the background color when recording/playing.
*/

    public partial class MainWindow : Window
    {
        // Gloabl Variables
        private string[] imageTypes = new string[]
        {
            ".bmp",".gif",".jpeg",".jpg",".png",
        };

        private string[]? imageFiles = new string[] { "/Instructions.jpg" };
        private int previousImage = 0;
        private int currentImage = 0;

        private bool isDescriptionChanged = false;

        private WaveInEvent waveIn;
        private WaveFileWriter writer;
        private WaveOutEvent waveOut;
        private AudioFileReader audioFile;

        // ****************************************
        public MainWindow()
        {
            InitializeComponent();

            string[] args = Environment.GetCommandLineArgs();
            if (args.Length > 1)
            {
                DirectoryInfo dir = new DirectoryInfo(args[1]);
                if (dir.Exists)
                {
                    LoadFromStart(args);
                }
                
            }
        }

        // ****************************************
        private void LoadFromStart(string[] args)
        {
            DirectoryInfo dir = new(args[1]);

            LoadImages(dir);
        }

        // ************

        private void LoadImages(DirectoryInfo dir)
        {
            imageFiles = (from files in dir.GetFiles()
                          where imageTypes.Contains(files.Extension.ToLower())
                          select files.FullName).ToArray();

            currentImage = imageFiles.Length;

            MoveNextImage();
        }

        // ************
        private void MoveNextImage()
        {
            if (imageFiles?.Length > 0)
            {
                previousImage = currentImage;

                if (currentImage >= imageFiles.Length - 1)
                {
                    currentImage = 0;
                }
                else
                {
                    currentImage += 1;
                }

                LoadImage(currentImage, previousImage);
            }
        }

        // **************
        private void MovePreviousImage()
        {
            if (imageFiles?.Length > 0)
            {
                previousImage = currentImage;

                if (currentImage < 1)
                {
                    currentImage = imageFiles.Length - 1;
                }
                else
                {
                    currentImage -= 1;
                }

                LoadImage(currentImage, previousImage);
            }
        }

        // **************
        private void LoadImage(int ci, int pi)
        {
            if (isDescriptionChanged)
            {
                SaveDescription(imageFiles[pi], ImageDesc.Text);
                isDescriptionChanged = false;
            }

            Title = $"Simple Image Viewer - {Path.GetFileName(imageFiles[ci])}";
            ScreenImage.Source = new BitmapImage(new Uri(imageFiles[ci], UriKind.Absolute));
            ImageDesc.Text = LoadDescription(imageFiles[ci]);
            PlayWav(true);
        }

        // **************

        private void MenuItem_LoadDirectory_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dlg = new OpenFileDialog
            {
                Title = "Select an image in the folder you want to load",
                Filter = "Image Files|*.jpg;*.jpeg;*.bmp;*.png;*.gif",
                CheckFileExists = true,
                CheckPathExists = true,
                Multiselect = false
            };

            if (dlg.ShowDialog() == true)
            {
                FileInfo fileInfo = new FileInfo(dlg.FileName);
                DirectoryInfo dir = fileInfo.Directory!;
                LoadImages(dir);
            }
        }

        // **************
        private void MenuItem_Exit_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        // **************
        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            switch (e.Key)
            {
                case Key.Right:
                    MoveNextImage();
                    break;

                case Key.Left:
                    MovePreviousImage();
                    break;

                case Key.Escape:
                    if (WindowState == WindowState.Maximized)
                    {
                        WindowState = WindowState.Normal;
                    }
                    else
                    {
                        Close();
                    }
                    break;

                default:
                    break;
            }
        }

        // **************
        private void Window_MouseDown(object sender, MouseButtonEventArgs e)
        {
            // if maximized, and cursor is ner left half, go previous image
            System.Windows.Point position = e.GetPosition(this);
            if (e.ChangedButton == MouseButton.Left)
            {
                if (position.X < ActualWidth / 2)
                {
                    MovePreviousImage();
                }
                else
                {
                    MoveNextImage();
                }
            }
        }

        // **************
        public static string LoadDescription(string imageName)
        {
            string MyImage = imageName.Substring(0, imageName.Length - 4);
            MyImage = MyImage + ".txt";

            string output = string.Empty;

            if (File.Exists(MyImage))
            {
                output = File.ReadAllText(MyImage);

                return output.ToString();
            }
            else
            {
                return string.Empty;
            }
        }

        // **************  **************

        private void DescriptionChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            isDescriptionChanged = true;
        }

        // **************
        public static void SaveDescription(string imageName, string description)
        {
            string myTxt = Path.ChangeExtension(imageName, ".txt");

            // If the description is not empty, save it to a text file with the same name as the image
            if (description.Length > 0)
            {
                File.WriteAllText(myTxt, description);
            }

            // if the description is empty, delete the text file if it exists
            if (File.Exists(myTxt) && description.Length == 0)
            {
                File.Delete(myTxt);
            }
        }

        // **************  **************

        private void RecordCheck(object sender, RoutedEventArgs e)
        {
            togRecord.Background = System.Windows.Media.Brushes.Red;
            faRecord.Icon = FontAwesome.WPF.FontAwesomeIcon.MicrophoneSlash;

            RecordWav(true);
        }

        // **************

        private void RecordUnchecked(object sender, RoutedEventArgs e)
        {
            togRecord.Background = System.Windows.Media.Brushes.LightGray;
            faRecord.Icon = FontAwesome.WPF.FontAwesomeIcon.Microphone;

            RecordWav(false);
        }

        // **************

        private void RecordWav(bool onOff)
        {
            string myFile = imageFiles[currentImage];
            string myWav = Path.ChangeExtension(myFile, ".wav");

            if (onOff)
            {
                waveIn = new WaveInEvent();
                waveIn.WaveFormat = new WaveFormat(44100, 1);

                writer = new WaveFileWriter(myWav, waveIn.WaveFormat);

                waveIn.DataAvailable += (s, e) =>
                {
                    writer.Write(e.Buffer, 0, e.BytesRecorded);
                };

                waveIn.RecordingStopped += (s, e) =>
                {
                    writer?.Dispose();
                    writer = null;
                    waveIn.Dispose();
                    waveIn = null;
                };

                waveIn.StartRecording();
            }
            else
            {
                waveIn?.StopRecording();
            }
        }

        // **************  **************

        private void PlayCheck(object sender, RoutedEventArgs e)
        {
            PlayWav(true);
        }

        // **************

        private void PlayUnchecked(object sender, RoutedEventArgs e)
        {
            PlayWav(false);
        }

        // **************

        private void PlayWav(bool onOff)
        {
            string myFile = imageFiles[currentImage];
            string myWav = Path.ChangeExtension(myFile, ".wav");

            if (File.Exists(myWav))
            {
                if (onOff)
                {
                    // If already playing, stop first
                    if (waveOut != null)
                    {
                        waveOut.Stop();
                        waveOut.Dispose();
                        waveOut = null;
                    }

                    audioFile = new AudioFileReader(myWav);
                    waveOut = new WaveOutEvent();

                    waveOut.Init(audioFile);

                    waveOut.PlaybackStopped += (s, e) =>
                    {
                        audioFile?.Dispose();
                        audioFile = null;

                        waveOut?.Dispose();
                        waveOut = null;
                    };

					togPlay.Background = System.Windows.Media.Brushes.Blue;
					faPlay.Icon = FontAwesome.WPF.FontAwesomeIcon.PlayCircle;
                    
                    waveOut.Play();
                    
                    waveOut.PlaybackStopped += (s, e) =>
                    {
                        togPlay.Background = System.Windows.Media.Brushes.LightGray;
                        faPlay.Icon = FontAwesome.WPF.FontAwesomeIcon.Play;
                    };
                }
                else
                {
					togPlay.Background = System.Windows.Media.Brushes.LightGray;
					faPlay.Icon = FontAwesome.WPF.FontAwesomeIcon.Play;
                    waveOut?.Stop();
                }
            }
        }

        // **************
    }
}