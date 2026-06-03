using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.IO;
using System.Linq;
using Microsoft.Win32;

namespace Lab22
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            // Заповнюємо випадаючі списки шрифтами системи та розмірами
            cmbFontFamily.ItemsSource = Fonts.SystemFontFamilies.OrderBy(f => f.Source);
            cmbFontSize.ItemsSource = new List<double>() { 8, 9, 10, 11, 12, 14, 16, 18, 20, 22, 24, 26, 28, 36, 48, 72 };

            // Одразу створюємо першу порожню вкладку при запуску
            CreateNewTab("Новий документ");
        }

        // ==========================================
        // 1. БАГАТОВІКОННІСТЬ (РОБОТА З ВКЛАДКАМИ)
        // ==========================================

        // Метод, який динамічно створює нову вкладку з текстовим полем
        private void CreateNewTab(string title)
        {
            TabItem newTab = new TabItem();
            newTab.Header = title;

            RichTextBox rtb = new RichTextBox();
            rtb.VerticalScrollBarVisibility = ScrollBarVisibility.Auto; // Додаємо скрол

            newTab.Content = rtb;
            tabDocuments.Items.Add(newTab);
            tabDocuments.SelectedItem = newTab; // Робимо нову вкладку активною
        }

        // Допоміжний метод: отримує текстове поле з тієї вкладки, яка зараз відкрита
        private RichTextBox? GetActiveRichTextBox()
        {
            if (tabDocuments.SelectedItem is TabItem activeTab)
            {
                return activeTab.Content as RichTextBox;
            }
            return null;
        }

        private void menuNew_Click(object sender, RoutedEventArgs e)
        {
            CreateNewTab("Новий документ");
        }

        // ==========================================
        // 2. ЗБЕРЕЖЕННЯ ТА ВІДКРИТТЯ (ФОРМАТ RTF)
        // ==========================================
        private void Open_Executed(object sender, ExecutedRoutedEventArgs e)
        {
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Filter = "Rich Text Format (*.rtf)|*.rtf|All files (*.*)|*.*";
            if (dlg.ShowDialog() == true)
            {
                // Створюємо нову вкладку з іменем файлу
                CreateNewTab(System.IO.Path.GetFileName(dlg.FileName));
                RichTextBox? rtb = GetActiveRichTextBox();

                if (rtb != null)
                {
                    FileStream fileStream = new FileStream(dlg.FileName, FileMode.Open);
                    TextRange range = new TextRange(rtb.Document.ContentStart, rtb.Document.ContentEnd);
                    range.Load(fileStream, DataFormats.Rtf);
                    fileStream.Close();
                }
            }
        }

        private void Save_Executed(object sender, ExecutedRoutedEventArgs e)
        {
            RichTextBox? rtb = GetActiveRichTextBox();
            if (rtb == null) return;

            SaveFileDialog dlg = new SaveFileDialog();
            dlg.Filter = "Rich Text Format (*.rtf)|*.rtf|All files (*.*)|*.*";
            if (dlg.ShowDialog() == true)
            {
                FileStream fileStream = new FileStream(dlg.FileName, FileMode.Create);
                TextRange range = new TextRange(rtb.Document.ContentStart, rtb.Document.ContentEnd);
                range.Save(fileStream, DataFormats.Rtf);
                fileStream.Close();

                // Оновлюємо назву поточної вкладки після збереження
                if (tabDocuments.SelectedItem is TabItem activeTab)
                {
                    activeTab.Header = System.IO.Path.GetFileName(dlg.FileName);
                }
            }
        }

        // ==========================================
        // 3. ФОРМАТУВАННЯ ТЕКСТУ (ШРИФТИ Й ВИРІВНЮВАННЯ)
        // ==========================================
        private void cmbFontFamily_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            RichTextBox? rtb = GetActiveRichTextBox();
            if (cmbFontFamily.SelectedItem != null && rtb != null)
            {
                // Застосовуємо шрифт до виділеного тексту
                rtb.Selection.ApplyPropertyValue(Inline.FontFamilyProperty, cmbFontFamily.SelectedItem);
                // Важливо: повертаємо курсор назад у текст, щоб можна було одразу друкувати
                rtb.Focus();
            }
        }

        private void cmbFontSize_TextChanged(object sender, TextChangedEventArgs e)
        {
            RichTextBox? rtb = GetActiveRichTextBox();

            // БЕЗПЕКА: Намагаємося правильно перетворити текст із меню на число (double)
            if (rtb != null && double.TryParse(cmbFontSize.Text, out double size))
            {
                if (size > 0) // Розмір не може бути мінусовим або нулем
                {
                    rtb.Selection.ApplyPropertyValue(Inline.FontSizeProperty, size);
                    rtb.Focus();
                }
            }
        }

        private void menuAlignLeft_Click(object sender, RoutedEventArgs e)
        {
            GetActiveRichTextBox()?.Selection.ApplyPropertyValue(Paragraph.TextAlignmentProperty, TextAlignment.Left);
        }

        private void menuAlignCenter_Click(object sender, RoutedEventArgs e)
        {
            GetActiveRichTextBox()?.Selection.ApplyPropertyValue(Paragraph.TextAlignmentProperty, TextAlignment.Center);
        }

        private void menuAlignRight_Click(object sender, RoutedEventArgs e)
        {
            GetActiveRichTextBox()?.Selection.ApplyPropertyValue(Paragraph.TextAlignmentProperty, TextAlignment.Right);
        }

        // ==========================================
        // 4. ДОДАТКОВІ ФУНКЦІЇ НА 100 БАЛІВ
        // ==========================================

        // Вставка зображення
        private void menuInsertImage_Click(object sender, RoutedEventArgs e)
        {
            RichTextBox? rtb = GetActiveRichTextBox();
            if (rtb == null) return;

            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Filter = "Images|*.png;*.jpg;*.jpeg;*.gif;*.bmp";
            if (dlg.ShowDialog() == true)
            {
                // Завантажуємо зображення
                BitmapImage bitmap = new BitmapImage(new Uri(dlg.FileName));
                Image image = new Image();
                image.Source = bitmap;

                // Обмежуємо ширину великих картинок, щоб не розривати текст
                image.Width = bitmap.Width > 600 ? 600 : bitmap.Width;
                image.Stretch = Stretch.Uniform;

                // Очищаємо виділений текст (якщо користувач щось виділив перед вставкою)
                rtb.Selection.Text = string.Empty;
                // Вставляємо картинку безпосередньо на поточну позицію курсора
                new InlineUIContainer(image, rtb.Selection.Start);
            }
        }

        // Локалізація
        private void menuLangUA_Click(object sender, RoutedEventArgs e)
        {
            menuFile.Header = "Файл";
            menuFormat.Header = "Формат";
            menuOptions.Header = "Опції";
            menuLanguage.Header = "Мова";
        }

        private void menuLangEN_Click(object sender, RoutedEventArgs e)
        {
            menuFile.Header = "File";
            menuFormat.Header = "Format";
            menuOptions.Header = "Options";
            menuLanguage.Header = "Language";
        }
    }
}