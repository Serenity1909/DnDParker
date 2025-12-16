using System.ComponentModel;
using System.Text.Json.Serialization;
using System.Windows.Media.Imaging;

namespace DnDParker.Core.Model
{
    public class Card
    {
        public string Name { get; set; }
        public string ImagePath { get; private set; }
        public string Category { get; private set; }
        public string Level { get; private set; }

        private BitmapImage _imageSource;
        [JsonIgnore]
        public BitmapImage ImageSource
        {
            get { return _imageSource; }
            set
            {
                _imageSource = value;
                OnPropertyChanged(nameof(ImageSource));
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public Card(string name, string imagePath, string category, string level)
        {
            Name = name;
            ImagePath = imagePath;
            Category = category;
            Level = level; // Initialisation du niveau de la carte

            try
            {
                ImageSource = new BitmapImage(new Uri(ImagePath, UriKind.RelativeOrAbsolute));
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Erreur de chargement de l'image : {ex.Message}\nPath: {ImagePath}");
            }
        }
    }
}
