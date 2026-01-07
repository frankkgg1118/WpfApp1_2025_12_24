namespace WpfApp1_2025_12_24
{
    // 對應 JSON 中的 "__extras" 物件
    // 通常包含 API Key 或其他附加資訊
    public class Extras
    {
        public string api_key { get; set; }
    }

    // 對應 JSON 中的 "fields" 陣列裡的項目
    // 這用來描述資料欄位的定義 (例如：欄位 ID 是 "pm2.5"，型別是 "text")
    public class Field
    {
        public string id { get; set; }    // 欄位代碼 (如: "pm2.5")
        public string type { get; set; }  // 資料型別 (如: "String", "Number")
        public Info info { get; set; }    // 詳細資訊物件
    }

    // 對應 JSON 中的 "info" 物件
    // 這裡存放的是給人看的中文名稱
    public class Info
    {
        public string label { get; set; } // 欄位顯示名稱 (如: "細懸浮微粒濃度")
    }

    // 對應 JSON 中的 "_links" 物件
    // 用於分頁 (上一頁、下一頁的連結)，在這個範例中比較少用到
    public class Links
    {
        public string start { get; set; }
        public string next { get; set; }
    }

    // ★ 最重要的類別：對應 JSON "records" 陣列裡的每一筆資料
    // 這裡的每一個屬性 (Property) 名稱，必須跟 JSON 裡的 Key 一模一樣 (大小寫也要符合)
    public class Record
    {
        public string sitename { get; set; }    // 測站名稱 (如: "臺南")
        public string county { get; set; }      // 縣市 (如: "臺南市")
        public string aqi { get; set; }         // 空氣品質指標
        public string pollutant { get; set; }   // 主要污染物
        public string status { get; set; }      // 狀態 (如: "良好", "普通")
        public string so2 { get; set; }         // 二氧化硫
        public string co { get; set; }          // 一氧化碳
        public string o3 { get; set; }          // 臭氧
        public string o3_8hr { get; set; }      // 臭氧 8 小時平均
        public string pm10 { get; set; }        // 懸浮微粒
        public string pm25 { get; set; }        // 細懸浮微粒 (PM2.5)
        public string no2 { get; set; }         // 二氧化氮
        public string nox { get; set; }         // 氮氧化物
        public string no { get; set; }          // 一氧化氮
        public string wind_speed { get; set; }  // 風速
        public string wind_direc { get; set; }  // 風向
        public string publishtime { get; set; } // 資料發布時間
        public string co_8hr { get; set; }      // 一氧化碳 8 小時平均
        public string pm25_avg { get; set; }    // PM2.5 平均
        public string pm10_avg { get; set; }    // PM10 平均
        public string so2_avg { get; set; }     // SO2 平均
        public string longitude { get; set; }   // 經度
        public string latitude { get; set; }    // 緯度
        public string siteid { get; set; }      // 測站 ID

        // ★ 注意：為什麼這邊全部都宣告成 string？
        // 雖然 PM2.5 應該是數字，但 API 有時候會傳回空字串 "" 或特殊字元 (如 "-") 代表儀器維修或無數據。
        // 如果直接宣告成 double，遇到空字串程式會當掉 (JsonException)。
        // 所以最安全的做法是先用 string 接資料，要運算時再用 double.TryParse 轉型。
    }

    // ★ 根類別 (Root Object)
    // 這是對應整個 JSON 回傳的最外層結構
    public class AQIData
    {
        // 欄位定義清單
        public List<Field> fields { get; set; }

        public string resource_id { get; set; }

        // 注意屬性名稱 "__extras" 前面有兩條底線，這是為了配合 API 的命名
        public Extras __extras { get; set; }

        public bool include_total { get; set; }
        public string total { get; set; }
        public string resource_format { get; set; }
        public string limit { get; set; }
        public string offset { get; set; }
        public Links _links { get; set; }

        // 這是我們最關心的：實際的觀測資料清單
        public List<Record> records { get; set; }
    }
}