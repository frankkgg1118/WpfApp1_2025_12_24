using System.Net.Http; // 用於發送 HTTP 請求
using System.Text.Json; // 用於解析 JSON 資料
using System.Windows;
using System.Windows.Controls;
using LiveCharts; // LiveCharts 圖表庫核心
using LiveCharts.Wpf; // LiveCharts WPF 支援

namespace WpfApp1_2025_12_24
{
    public partial class MainWindow : Window
    {
        // 定義 API URL，這是環境部 AQI 的公開資料接口
        String aqiURL = "https://data.moenv.gov.tw/api/v2/aqx_p_432?api_key=b7df779e-71a6-4148-8379-5afbd441d803&limit=1000&sort=ImportDate%20desc&format=JSON";

        // 資料模型物件
        AQIData aqiData = new AQIData();
        List<Field> fields = new List<Field>();   // 儲存欄位定義 (例如: 欄位名稱、ID)
        List<Record> records = new List<Record>(); // 儲存實際的觀測資料

        // LiveCharts 的 SeriesCollection，用來存放要畫在圖表上的數據系列
        SeriesCollection seriesCollection = new SeriesCollection();

        // 儲存使用者在 DataGrid 中「選取」的列，預設會是全部資料
        List<Record> selectedRecords = new List<Record>();

        public MainWindow()
        {
            InitializeComponent();
            UrlTextBox.Text = aqiURL; // 將 URL 預設顯示在介面上
        }

        // 按鈕事件：抓取資料
        // 使用 async void 是因為這是事件處理器 (Event Handler)，且需要等待網路回應
        private async void GetAqiButton_Click(object sender, RoutedEventArgs e)
        {
            string url = UrlTextBox.Text;
            ContentTextBox.Text = "抓取資料中......"; // 提示使用者

            // 呼叫非同步方法抓取字串資料
            String data = await GetAQIAsync(url);
            ContentTextBox.Text = data; // 顯示原始 JSON 字串

            // 將 JSON 字串反序列化 (Deserialize) 成 C# 物件
            aqiData = JsonSerializer.Deserialize<AQIData>(data);

            // 轉換並儲存欄位與紀錄
            fields = aqiData.fields.ToList();
            records = aqiData.records.ToList();
            selectedRecords = records; // 預設選取所有資料

            // 更新狀態列
            StatusBarText.Text = $"欄位數: {fields.Count}, 紀錄數: {records.Count}";

            // 呼叫顯示資料的方法
            DisplayAqiData();
        }

        // 方法：顯示資料並動態產生 CheckBox
        private void DisplayAqiData()
        {
            // 將資料綁定到 DataGrid 表格
            RecordDataGrid.ItemsSource = records;

            // 取得第一筆資料，用來判斷哪些欄位是「數值」可以用來畫圖
            Record record = records[0];
            FieldWrapPanel.Children.Clear(); // 清空舊的 CheckBox

            // 遍歷所有欄位定義
            foreach (Field field in fields)
            {
                // ★ 關鍵技術：Reflection (反射)
                // 因為 field.id 是字串 (例如 "pm2.5")，我們無法直接寫 record.pm2.5
                // 所以必須使用 GetProperty 動態取得該屬性的資訊
                var propertyInfo = record.GetType().GetProperty(field.id);

                if (propertyInfo != null)
                {
                    // 取得該屬性的值，並轉成字串
                    var value = propertyInfo.GetValue(record) as String;

                    // 檢查這個值是否能轉成數字 (double)
                    // 只有數值型的欄位 (如 PM2.5) 才產生 CheckBox，文字型 (如 測站名稱) 則跳過
                    if (double.TryParse(value, out double v))
                    {
                        CheckBox cb = new CheckBox
                        {
                            Content = field.info.label, // 顯示名稱 (如 "細懸浮微粒")
                            Tag = field.id,             // 藏入實際 ID (如 "pm2.5")，之後畫圖要用
                            Margin = new Thickness(3),
                            FontSize = 14,
                            FontWeights = FontWeights.Bold,
                            Width = 150
                        };

                        // 當勾選或取消勾選時，觸發更新圖表
                        cb.Checked += UpdateChart;
                        cb.Unchecked += UpdateChart;

                        // 加入介面
                        FieldWrapPanel.Children.Add(cb);
                    }
                }
            }
        }

        // 方法：更新圖表 (核心繪圖邏輯)
        private void UpdateChart(object sender, RoutedEventArgs e)
        {
            seriesCollection.Clear(); // 清空目前的圖表

            // 檢查每一個動態產生的 CheckBox
            foreach (CheckBox cb in FieldWrapPanel.Children)
            {
                // 如果有被勾選
                if (cb.IsChecked == true)
                {
                    List<String> labels = new List<String>(); // 存 X 軸標籤 (測站名)
                    String tag = cb.Tag as String;            // 取出欄位 ID (例如 "pm2.5")

                    // 建立一個柱狀圖系列
                    ColumnSeries columnSeries = new ColumnSeries();
                    ChartValues<double> values = new ChartValues<double>();

                    // 只針對「被選取」的資料列 (selectedRecords) 進行處理
                    foreach (Record r in selectedRecords)
                    {
                        // 再次使用反射 (Reflection) 根據 ID 取出對應的屬性值
                        var propertyInfo = r.GetType().GetProperty(tag);
                        if (propertyInfo != null)
                        {
                            var value = propertyInfo.GetValue(r) as String;
                            // 轉成數字並加入圖表數據中
                            if (double.TryParse(value, out double v))
                            {
                                values.Add(v);
                                labels.Add(r.sitename); // 記錄對應的測站名稱
                            }
                        }
                    }

                    // 設定圖表數據
                    columnSeries.Values = values;
                    columnSeries.Title = tag; // 圖例名稱
                    // 設定滑鼠移上去顯示的提示文字 (Tooltip format)
                    columnSeries.LabelPoint = point => $"{labels[(int)point.X]}: {point.Y.ToString()}";

                    seriesCollection.Add(columnSeries);
                }
            }
            // 將準備好的數據指派給圖表控制項
            AqiChart.Series = seriesCollection;
        }

        // 非同步網路請求方法
        [Image of async await data fetching flow chart]
        private async Task<string> GetAQIAsync(string url)
        {
            try
            {
                // 建立 HttpClient 實例 (注意：在正式專案中通常建議共用 HttpClient)
                using (var client = new HttpClient())
                {
                    // 發送 GET 請求，並等待回應 (await)
                    var response = await client.GetAsync(url);

                    if (response.IsSuccessStatusCode)
                    {
                        // 讀取內容字串
                        var content = await response.Content.ReadAsStringAsync();
                        return content;
                    }
                    else
                    {
                        ContentTextBox.Text = $"Error: {response.StatusCode}";
                        return null;
                    }
                }
            }
            catch (Exception ex)
            {
                ContentTextBox.Text = $"Exception: {ex.Message}";
                return null;
            }
        }

        // 事件：DataGrid 自動產生列時，加上行號 (Row Header)
        private void RecordDataGrid_LoadingRow(object sender, System.Windows.Controls.DataGridRowEventArgs e)
        {
            e.Row.Header = (e.Row.GetIndex() + 1).ToString();
        }

        // 事件：當使用者在表格中選取不同列時觸發
        private void RecordDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // 將選取的項目轉型回 List<Record>
            selectedRecords = RecordDataGrid.SelectedItems.OfType<Record>().ToList();

            // 更新狀態列
            StatusBarText.Text = $"欄位數: {fields.Count}, 紀錄數: {records.Count}, 已選取紀錄數: {selectedRecords.Count}";

            // ★ 重要：這裏通常建議呼叫 UpdateChart(null, null) 
            // 這樣選取改變時，圖表才會即時跟著只顯示選取的項目
            // 目前你的程式碼只有在 CheckBox 改變時才重畫，若要連動選取，建議加上重畫邏輯
        }
    }
}