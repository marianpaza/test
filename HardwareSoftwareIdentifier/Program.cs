using System;
using System.Collections.Generic;
using System.IO;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using iText.Kernel.Pdf;
using iText.Layout;
using iText.Layout.Element;
using iText.Layout.Properties;

namespace HardwareSoftwareIdentifier
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("=== Platforma de Identificare Facilitati Hardware-Software ===");
            Console.WriteLine("URL: http://ac.upg-ploiesti.ro/laboratoare.php");
            Console.WriteLine();

            try
            {
                // Configurare Selenium WebDriver
                var chromeOptions = new ChromeOptions();
                chromeOptions.AddArgument("--headless");
                chromeOptions.AddArgument("--no-sandbox");
                chromeOptions.AddArgument("--disable-dev-shm-usage");
                chromeOptions.AddArgument("--disable-gpu");
                chromeOptions.AddArgument("--window-size=1920,1080");

                using (var driver = new ChromeDriver(chromeOptions))
                {
                    driver.Manage().Timeouts().ImplicitWait = TimeSpan.FromSeconds(10);

                    Console.WriteLine("Se acceseaza site-ul...");
                    driver.Navigate().GoToUrl("http://ac.upg-ploiesti.ro/laboratoare.php");

                    // Asteptam sa se incarce pagina
                    System.Threading.Thread.Sleep(3000);

                    var laboratoare = new List<LaboratorInfo>();

                    // Extragem informatiile despre laboratoare
                    // Cautam toate elementele care contin informatii despre laboratoare
                    var pageSource = driver.PageSource;
                    
                    // Incercam sa extragem laboratoarele din tabela sau div-uri
                    var tableRows = driver.FindElements(By.TagName("tr"));
                    
                    Console.WriteLine($"S-au gasit {tableRows.Count} randuri in pagina.");

                    // Alternativ, extragem tot textul si il procesam
                    var bodyText = driver.FindElement(By.TagName("body")).Text;
                    
                    // Procesam continutul paginii pentru a identifica laboratoarele
                    var labSections = driver.FindElements(By.XPath("//table | //div[contains(@class, 'lab')] | //div[contains(@id, 'lab')]"));
                    
                    Console.WriteLine($"S-au gasit {labSections.Count} sectiuni potential laboratoare.");

                    // Extragem informatii structurate
                    ExtractLaboratoareInfo(driver, laboratoare);

                    if (laboratoare.Count == 0)
                    {
                        // Daca nu am gasit structurat, incercam o abordare alternativa
                        ExtractLaboratoareAlternative(driver, laboratoare);
                    }

                    Console.WriteLine($"\nTotal laboratoare identificate: {laboratoare.Count}");

                    // Generare PDF
                    GeneratePdf(laboratoare);

                    Console.WriteLine("\nProces finalizat cu succes!");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Eroare: {ex.Message}");
                Console.WriteLine($"Detalii: {ex.StackTrace}");
            }

            Console.WriteLine("\nApasati orice tasta pentru a iesi...");
            Console.ReadKey();
        }

        static void ExtractLaboratoareInfo(IWebDriver driver, List<LaboratorInfo> laboratoare)
        {
            // Incercam sa gasim tabelele cu informatii despre laboratoare
            var tables = driver.FindElements(By.TagName("table"));
            
            foreach (var table in tables)
            {
                var rows = table.FindElements(By.TagName("tr"));
                
                foreach (var row in rows)
                {
                    var cells = row.FindElements(By.TagName("td"));
                    if (cells.Count >= 2)
                    {
                        var text = row.Text.Trim();
                        if (!string.IsNullOrEmpty(text) && text.Length > 10)
                        {
                            // Verificam daca pare a fi informatie despre laborator
                            if (text.ToLower().Contains("laborator") || 
                                text.ToLower().Contains("hardware") || 
                                text.ToLower().Contains("software") ||
                                text.ToLower().Contains("calculator") ||
                                text.ToLower().Contains("pc"))
                            {
                                var info = new LaboratorInfo
                                {
                                    Descriere = text,
                                    DataExtragerii = DateTime.Now
                                };
                                laboratoare.Add(info);
                            }
                        }
                    }
                }
            }
        }

        static void ExtractLaboratoareAlternative(IWebDriver driver, List<LaboratorInfo> laboratoare)
        {
            // Abordare alternativa: extragem toate paragrafele si heading-urile
            var paragraphs = driver.FindElements(By.TagName("p"));
            var headings = driver.FindElements(By.XPath("//h1 | //h2 | //h3 | //h4 | //h5 | //h6"));

            var allElements = new List<IWebElement>();
            allElements.AddRange(headings);
            allElements.AddRange(paragraphs);

            foreach (var element in allElements)
            {
                var text = element.Text.Trim();
                if (!string.IsNullOrEmpty(text) && text.Length > 20)
                {
                    var info = new LaboratorInfo
                    {
                        Titlu = element.TagName.ToUpper(),
                        Descriere = text,
                        DataExtragerii = DateTime.Now
                    };
                    laboratoare.Add(info);
                }
            }

            // Extragem si link-urile care pot contine informatii
            var links = driver.FindElements(By.TagName("a"));
            foreach (var link in links)
            {
                var linkText = link.Text.Trim();
                var href = link.GetAttribute("href");
                
                if (!string.IsNullOrEmpty(linkText) && linkText.Length > 5)
                {
                    if (linkText.ToLower().Contains("laborator") || 
                        linkText.ToLower().Contains("facilitati") ||
                        linkText.ToLower().Contains("echipamente"))
                    {
                        var info = new LaboratorInfo
                        {
                            Titlu = "Link",
                            Descriere = $"{linkText} - {href}",
                            DataExtragerii = DateTime.Now
                        };
                        laboratoare.Add(info);
                    }
                }
            }
        }

        static void GeneratePdf(List<LaboratorInfo> laboratoare)
        {
            try
            {
                // Determinam calea catre Desktop
                string desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                
                // Daca suntem pe Linux (in cazul de fata), folosim un fallback
                if (string.IsNullOrEmpty(desktopPath) || !Directory.Exists(desktopPath))
                {
                    desktopPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Desktop");
                    if (!Directory.Exists(desktopPath))
                    {
                        desktopPath = "/workspace"; // Fallback la workspace
                    }
                }

                string pdfPath = Path.Combine(desktopPath, "Laboratoare_UPG_Ploiesti.pdf");
                
                Console.WriteLine($"\nSe genereaza PDF-ul: {pdfPath}");

                // Cream documentul PDF folosind iText7
                using (var writer = new PdfWriter(pdfPath))
                using (var pdf = new PdfDocument(writer))
                using (var document = new Document(pdf))
                {
                    // Adaugam titlul
                    var title = new Paragraph("Platforma de Identificare Facilitati Hardware-Software\nLaboratoare UPG Ploiesti")
                        .SetFontSize(18)
                        .SetBold()
                        .SetTextAlignment(TextAlignment.CENTER);
                    document.Add(title);

                    document.Add(new Paragraph("\n"));

                    // Data generarii
                    var dateParagraph = new Paragraph($"Data generarii: {DateTime.Now:dd.MM.yyyy HH:mm}")
                        .SetFontSize(12)
                        .SetTextAlignment(TextAlignment.CENTER);
                    document.Add(dateParagraph);

                    document.Add(new Paragraph("\n"));
                    document.Add(new Paragraph("========================================").SetFontSize(10));
                    document.Add(new Paragraph("\n"));

                    // Adaugam informatiile despre fiecare laborator
                    int index = 1;
                    foreach (var lab in laboratoare)
                    {
                        var sectionTitle = new Paragraph($"Laborator #{index}")
                            .SetFontSize(14)
                            .SetBold();
                        document.Add(sectionTitle);

                        if (!string.IsNullOrEmpty(lab.Titlu))
                        {
                            document.Add(new Paragraph($"Tip: {lab.Titlu}").SetFontSize(11));
                        }

                        document.Add(new Paragraph($"Descriere: {lab.Descriere}").SetFontSize(11));
                        document.Add(new Paragraph($"Data extragerii: {lab.DataExtragerii:dd.MM.yyyy HH:mm:ss}").SetFontSize(10));

                        document.Add(new Paragraph("----------------------------------------").SetFontSize(8));
                        document.Add(new Paragraph("\n"));

                        index++;
                    }

                    // Adaugam un footer cu statistici
                    document.Add(new Paragraph("\n"));
                    document.Add(new Paragraph($"Total laboratoare/facilitati identificate: {laboratoare.Count}")
                        .SetFontSize(12)
                        .SetBold());

                    document.Add(new Paragraph("\n"));
                    document.Add(new Paragraph("Acest raport a fost generat automat folosind Selenium WebDriver si iText7.")
                        .SetFontSize(9)
                        .SetItalic()
                        .SetTextAlignment(TextAlignment.CENTER));
                }

                Console.WriteLine($"PDF-ul a fost salvat cu succes la: {pdfPath}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Eroare la generarea PDF: {ex.Message}");
                throw;
            }
        }
    }

    public class LaboratorInfo
    {
        public string Titlu { get; set; }
        public string Descriere { get; set; }
        public DateTime DataExtragerii { get; set; }
    }
}
