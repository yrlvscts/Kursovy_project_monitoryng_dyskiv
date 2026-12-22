using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Security;
using System.Text;
using System.Windows.Forms;
namespace DiskSpaceMonitor
{
    public class MainForm : Form
    {
        //створення елементів форми
        private DataGridView table = new DataGridView();
        private NumericUpDown interval = new NumericUpDown();
        private NumericUpDown threshold = new NumericUpDown();
        private CheckBox systemOnly = new CheckBox();
        private Button start = new Button();
        private Button stop = new Button();
        private Button export = new Button();
        private Label warning = new Label();
        private Label lastUpdate = new Label();
        private Label mode = new Label();
        private Timer timer = new Timer();
        private string csv = "";
        // створення головного вікна
        public MainForm()
        {
            //налаштування вікна
            Text = "Монітор вільного простору дисків";
            ClientSize = new Size(840, 420);
            Font = SystemFonts.MessageBoxFont;
            BackColor = SystemColors.Control;
            ForeColor = Color.Black;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.Font;
            // налаштування інтервалу
            Label intervalLabel = new Label();
            intervalLabel.Text = "Інтервал, с:";
            intervalLabel.SetBounds(12, 16, 85, 24);
            interval.SetBounds(100, 12, 70, 26);
            interval.Minimum = 5;
            interval.Maximum = 3600;
            interval.Value = 60;
            // налаштування порогу
            Label thresholdLabel = new Label();
            thresholdLabel.Text = "Поріг, %:";
            thresholdLabel.SetBounds(190, 16, 75, 24);
            threshold.SetBounds(270, 12, 70, 26);
            threshold.Minimum = 1;
            threshold.Maximum = 100;
            threshold.Value = 10;
            // вибір лише диска windows
            systemOnly.Text = "Лише диск Windows";
            systemOnly.SetBounds(370, 12, 230, 28);
            systemOnly.Checked = true;
            // додавання кнопок
            Button refresh = new Button();
            refresh.Text = "Оновити";
            refresh.SetBounds(12, 52, 110, 30);
            refresh.Click += RefreshClick;
            start.Text = "Почати";
            start.SetBounds(132, 52, 110, 30);
            start.Click += StartClick;
            stop.Text = "Зупинити";
            stop.SetBounds(252, 52, 110, 30);
            stop.Enabled = false;
            stop.Click += StopClick;
            export.Text = "Зберегти CSV";
            export.SetBounds(372, 52, 140, 30);
            export.Enabled = false;
            export.Click += ExportClick;
            // налаштування таблиці
            table.SetBounds(12, 96, 816, 220);
            table.ReadOnly = true;
            table.AllowUserToAddRows = false;
            table.AllowUserToDeleteRows = false;
            table.AllowUserToResizeRows = false;
            table.RowHeadersVisible = false;
            table.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            table.BackgroundColor = Color.White;
            table.DefaultCellStyle.BackColor = Color.White;
            table.DefaultCellStyle.ForeColor = Color.Black;
            table.DefaultCellStyle.SelectionBackColor = Color.White;
            table.DefaultCellStyle.SelectionForeColor = Color.Black;
            //додавання стовпців
            table.Columns.Add("Drive", "Диск");
            table.Columns.Add("Total", "Усього, ГіБ");
            table.Columns.Add("Used", "Зайнято, ГіБ");
            table.Columns.Add("Free", "Вільно, ГіБ");
            table.Columns.Add("Percent", "Вільно, %");
            table.Columns.Add("State", "Стан");
            table.Columns[0].FillWeight = 130;
            table.Columns[5].FillWeight = 170;
            foreach (DataGridViewColumn column in table.Columns)
                column.SortMode = DataGridViewColumnSortMode.NotSortable;
            //розміщення повідомлень
            warning.SetBounds(12, 328, 816, 40);
            lastUpdate.SetBounds(12, 370, 816, 22);
            mode.Text = "Автооновлення зупинено.";
            mode.SetBounds(12, 395, 816, 22);
            //додавання елементів у вікно
            Controls.AddRange(new Control[] {
                intervalLabel, interval, thresholdLabel, threshold,
                systemOnly, refresh, start, stop, export, table,
                warning, lastUpdate, mode
            });
            timer.Interval = (int)interval.Value * 1000;
            //підключення таймера та подій
            timer.Tick += TimerTick;
            interval.ValueChanged += IntervalChanged;
            threshold.ValueChanged += RefreshClick;
            systemOnly.CheckedChanged += RefreshClick;
            Shown += RefreshClick;
        }
        //функція перевірки дисків
        private void RefreshDisks()
        {
            // очищення таблиці та створення csv
            table.Rows.Clear();
            StringBuilder result = new StringBuilder();
            result.AppendLine("Time;Drive;TotalBytes;UsedBytes;FreeBytes;FreePercent;State");
            DateTime time = DateTime.Now;
            // визначення диска windows
            string windowsDrive = Path.GetPathRoot(Environment.SystemDirectory);
            string lowDrives = "";
            int count = 0;
            int errors = 0;
            //перебір доступних дисків
            foreach (DriveInfo disk in DriveInfo.GetDrives())
            {
                //відбір диска windows
                if (systemOnly.Checked && !string.Equals(disk.Name,
                    windowsDrive, StringComparison.OrdinalIgnoreCase))
                    continue;
                try
                {
                    //відбір готових томів
                    if (disk.DriveType != DriveType.Fixed || !disk.IsReady)
                        continue;
                    long total = disk.TotalSize; // читання обсягів диска
                    long free = disk.TotalFreeSpace;
                    if (total <= 0 || free < 0 || free > total)
                        throw new IOException("Некоректний розмір тому.");
                    //розрахунок зайнятого місця
                    long used = total - free;
                    double percent = 100.0 * free / total;
                    bool low = percent <= (double)threshold.Value;
                    string state = low ? "Мало місця" : "Достатньо місця";
                    string name = disk.Name;
                    if (string.Equals(name, windowsDrive,
                        StringComparison.OrdinalIgnoreCase))
                        name += " (Windows)";
                    //додавання даних у таблицю
                    table.Rows.Add(name,
                        (total / 1073741824.0).ToString("F2"),
                        (used / 1073741824.0).ToString("F2"),
                        (free / 1073741824.0).ToString("F2"),
                        percent.ToString("F2"), state);
                    if (low) // додавання диска в попередження
                        lowDrives += disk.Name + " ";
                    //додавання рядка csv
                    result.AppendLine(string.Join(";", new string[] {
                        time.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                        disk.Name, total.ToString(CultureInfo.InvariantCulture),
                        used.ToString(CultureInfo.InvariantCulture),
                        free.ToString(CultureInfo.InvariantCulture),
                        percent.ToString("F2", CultureInfo.InvariantCulture), state
                    }));
                    count++;
                }
                //обробка помилок читання
                catch (IOException)
                {
                    table.Rows.Add(disk.Name, "", "", "", "", "Дані недоступні");
                    errors++;
                }
                catch (UnauthorizedAccessException)
                {
                    table.Rows.Add(disk.Name, "", "", "", "", "Немає доступу");
                    errors++;
                }
                catch (SecurityException)
                {
                    table.Rows.Add(disk.Name, "", "", "", "", "Немає дозволу");
                    errors++;
                }
            }
            //оновлення результату і повідомлень
            csv = result.ToString();
            export.Enabled = count > 0;
            table.ClearSelection();
            warning.Text = count == 0 ? "Немає доступних даних про локальні диски." :
                (lowDrives.Length == 0 ? "Вільного місця достатньо за заданим порогом." :
                "Увага! Вільне місце не перевищує поріг: " + lowDrives);
            lastUpdate.Text = string.Format("Оновлено: {0:HH:mm:ss}. Дисків: {1}. Помилок: {2}.",
                time, count, errors);
        }
        //функція для оновлення даних
        private void RefreshClick(object sender, EventArgs e)
        {
            RefreshDisks();
        }
        //оновлення за таймером
        private void TimerTick(object sender, EventArgs e)
        {
            RefreshDisks();
        }
        // увімкнення автооновлення
        private void StartClick(object sender, EventArgs e)
        {
            timer.Start();
            start.Enabled = false;
            stop.Enabled = true;
            mode.Text = "Автооновлення увімкнено.";
            RefreshDisks();
        }
        // зупинка автооновлення
        private void StopClick(object sender, EventArgs e)
        {
            timer.Stop();
            start.Enabled = true;
            stop.Enabled = false;
            mode.Text = "Автооновлення зупинено.";
        }
        // зміна інтервалу
        private void IntervalChanged(object sender, EventArgs e)
        {
            timer.Interval = (int)interval.Value * 1000;
        }
        //функція для збереження csv
        private void ExportClick(object sender, EventArgs e)
        {
            string snapshot = csv;
            //вибір файла для збереження
            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Filter = "CSV (*.csv)|*.csv";
                dialog.DefaultExt = "csv";
                dialog.FileName = "disk_space.csv";
                if (dialog.ShowDialog() != DialogResult.OK)
                    return;
                try
                {
                    //запис csv у utf-8
                    File.WriteAllText(dialog.FileName, snapshot, new UTF8Encoding(true));
                    MessageBox.Show("Дані збережено.", "Збереження");
                }
                catch (IOException ex)
                {
                    MessageBox.Show("Не вдалося записати файл: " + ex.Message,
                        "Помилка збереження");
                }
                catch (UnauthorizedAccessException ex)
                {
                    MessageBox.Show("Немає доступу до файла: " + ex.Message,
                        "Помилка збереження");
                }
                catch (SecurityException ex)
                {
                    MessageBox.Show("Немає дозволу на запис: " + ex.Message,
                        "Помилка збереження");
                }
            }
        }
        //зупинка таймера під час закриття
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            timer.Stop();
            timer.Dispose();
            base.OnFormClosed(e);
        }
    }
}
