using DocumentSearch.Services.Interfaces;
using Tesseract;
namespace DocumentSearch.Services.Implementationss
{
    public class OcrService : IOcrService
    {
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<OcrService> _logger;

        public OcrService(IWebHostEnvironment environment, ILogger<OcrService> logger)
        {
            _environment = environment;
            _logger = logger;
        }

        public string ExtractTextFromImage(string imagePath)
        {
            var tessDataPath = Path.Combine(
                _environment.ContentRootPath,
                "tessData");

            using var engine = new TesseractEngine(
                tessDataPath,
                "eng",
                EngineMode.Default);

            using var original = Pix.LoadFromFile(imagePath);
            using var prepared = Preprocess(original);

            using var page = engine.Process(prepared ?? original);

            return page.GetText();
        }

        // Phone photos and scans (coloured paper, shadows, uneven lighting) OCR very poorly
        // when handed to Tesseract as-is. Converting to grayscale, straightening, and applying
        // Sauvola adaptive binarization gives Tesseract clean black-on-white text.
        // Returns null when preprocessing isn't possible, so the original image is used.
        private Pix? Preprocess(Pix original)
        {
            Pix? gray = null;
            Pix? deskewed = null;
            try
            {
                if (original.Depth == 1)
                    return null; // already black and white

                gray = original.Depth == 32 ? original.ConvertRGBToGray() : null;
                var source = gray ?? original;
                if (source.Depth != 8)
                    return null;

                deskewed = source.Deskew();
                return deskewed.BinarizeSauvolaTiled(25, 0.35f, 1, 1);
            }
            catch (Exception exception)
            {
                _logger.LogWarning(exception, "OCR preprocessing failed; using the original image.");
                return null;
            }
            finally
            {
                deskewed?.Dispose();
                gray?.Dispose();
            }
        }
    }
}
