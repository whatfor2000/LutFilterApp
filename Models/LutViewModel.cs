using System.Windows.Media;
using LutFilterApp.Services;

namespace LutFilterApp.Models
{
    public class LutViewModel
    {
        public string Name { get; set; }
        public ImageSource PreviewImage { get; set; }
        public LutParser Parser { get; set; }
    }
}
