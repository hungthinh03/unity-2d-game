using System;
using UnityEngine;

namespace NordicPlatformer.ARGame
{
    public enum ARQuizAnswer
    {
        A = 0,
        B = 1
    }

    [Serializable]
    public struct ARQuizQuestion
    {
        public string prompt;
        public string optionA;
        public string optionB;
        public ARQuizAnswer correct;
    }

    /// <summary>
    /// Ngân hàng câu hỏi lịch sử / địa lý / toán học ngắn gọn, đọc rõ từ xa cho móc giáo dục trên Tường Gỗ.
    /// </summary>
    public static class ARQuizDatabase
    {
        private static readonly ARQuizQuestion[] Questions =
        {
            new ARQuizQuestion
            {
                prompt = "Chiến thắng Bạch Đằng năm 938 do ai lãnh đạo?",
                optionA = "Ngô Quyền",
                optionB = "Lý Thường Kiệt",
                correct = ARQuizAnswer.A
            },
            new ARQuizQuestion
            {
                prompt = "Đỉnh núi cao nhất Việt Nam là đỉnh nào?",
                optionA = "Bà Đen",
                optionB = "Fansipan",
                correct = ARQuizAnswer.B
            },
            new ARQuizQuestion
            {
                prompt = "Phép tính 18 × 4 có kết quả bằng bao nhiêu?",
                optionA = "72",
                optionB = "68",
                correct = ARQuizAnswer.A
            },
            new ARQuizQuestion
            {
                prompt = "Kinh đô của nước Đại Cồ Việt dưới triều Đinh ở đâu?",
                optionA = "Thăng Long",
                optionB = "Hoa Lư",
                correct = ARQuizAnswer.B
            },
            new ARQuizQuestion
            {
                prompt = "Sông nào dài nhất chảy qua lãnh thổ Việt Nam?",
                optionA = "Sông Mê Kông",
                optionB = "Sông Hồng",
                correct = ARQuizAnswer.A
            },
            new ARQuizQuestion
            {
                prompt = "144 chia cho 12 bằng bao nhiêu?",
                optionA = "14",
                optionB = "12",
                correct = ARQuizAnswer.B
            },
            new ARQuizQuestion
            {
                prompt = "Vị vua nào đã dời đô về thành Thăng Long năm 1010?",
                optionA = "Lý Thái Tổ",
                optionB = "Trần Nhân Tông",
                correct = ARQuizAnswer.A
            },
            new ARQuizQuestion
            {
                prompt = "Hành tinh nào nằm gần Mặt Trời nhất?",
                optionA = "Sao Kim",
                optionB = "Sao Thủy",
                correct = ARQuizAnswer.B
            },
            new ARQuizQuestion
            {
                prompt = "Góc vuông có số đo bằng bao nhiêu độ?",
                optionA = "90°",
                optionB = "180°",
                correct = ARQuizAnswer.A
            },
            new ARQuizQuestion
            {
                prompt = "Vịnh Hạ Long thuộc tỉnh nào của nước ta?",
                optionA = "Hải Phòng",
                optionB = "Quảng Ninh",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 1 (Đáp án gốc: C)
            new ARQuizQuestion
            {
                prompt = "Quốc gia nào sau đây tham gia thành lập Liên bang Cộng hòa xã hội chủ nghĩa Xô viết vào năm 1922?",
                optionA = "Nga",
                optionB = "Anh",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 2 (Đáp án gốc: A)
            new ARQuizQuestion
            {
                prompt = "Cuộc khởi nghĩa nào sau đây chống lại ách đô hộ của nhà Đông Hán bùng nổ vào năm 40?",
                optionA = "Khởi nghĩa Bà Triệu",
                optionB = "Khởi nghĩa Hai Bà Trưng",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 3 (Đáp án gốc: D)
            new ARQuizQuestion
            {
                prompt = "Thắng lợi của Cách mạng tháng Mười Nga (1917) là một trong những yếu tố dẫn đến sự thành lập quốc gia nào sau đây vào năm 1922?",
                optionA = "Liên Xô",
                optionB = "Tây Ban Nha",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 4 (Đáp án gốc: A)
            new ARQuizQuestion
            {
                prompt = "Vị vua nào sau đây đã tiến hành cải cách ở Đại Việt vào nửa sau thế kỉ XV?",
                optionA = "Minh Mạng",
                optionB = "Lê Thánh Tông",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 5 (Đáp án gốc: B)
            new ARQuizQuestion
            {
                prompt = "Cuộc khởi nghĩa nào sau đây chống lại ách đô hộ của nhà Minh diễn ra vào đầu thế kỉ XV?",
                optionA = "Khởi nghĩa Lam Sơn",
                optionB = "Khởi nghĩa Bà Triệu",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 6 (Đáp án gốc: A)
            new ARQuizQuestion
            {
                prompt = "Hầu hết người Chăm ở tỉnh An Giang (trước năm 2025) theo tôn giáo nào sau đây?",
                optionA = "Phật giáo",
                optionB = "Hồi giáo",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 7 (Đáp án gốc: D)
            new ARQuizQuestion
            {
                prompt = "Cuộc cách mạng công nghiệp lần thứ tư còn có tên khác là gì?",
                optionA = "Cách mạng 4.0",
                optionB = "Cách mạng 1.0",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 8 (Đáp án gốc: A)
            new ARQuizQuestion
            {
                prompt = "Hệ thống thuộc địa thế giới ban đầu đem lại nhiều quyền lợi cho những nước nào?",
                optionA = "Mỹ và Đức",
                optionB = "Anh và Pháp",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 9 (Đáp án gốc: A)
            new ARQuizQuestion
            {
                prompt = "Theo ghi chú bản đồ trong bộ Thiên Nam tứ chí lộ đồ thư biên soạn vào thế kỉ XVII, quần đảo Hoàng Sa và quần đảo Trường Sa thuộc phủ nào?",
                optionA = "Tư Nghĩa",
                optionB = "Thuận Hóa",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 10 (Đáp án gốc: D)
            new ARQuizQuestion
            {
                prompt = "Triều đại phong kiến Việt Nam nào đã tổ chức cuộc kháng chiến chống quân Tống xâm lược ở thế kỉ XI?",
                optionA = "Triều Nguyễn",
                optionB = "Triều Lý",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 11 (Đáp án gốc: C)
            new ARQuizQuestion
            {
                prompt = "Quốc gia nào ở khu vực Mỹ La-tinh đi lên xây dựng chủ nghĩa xã hội sau Chiến tranh thế giới thứ hai?",
                optionA = "Cu-ba",
                optionB = "Xin-ga-po",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 12 (Đáp án gốc: C)
            new ARQuizQuestion
            {
                prompt = "Cuộc khởi nghĩa Lam Sơn (1418-1427) diễn ra nhằm chống lại ách đô hộ của triều đại phong kiến nào ở Trung Quốc?",
                optionA = "Nhà Đường",
                optionB = "Nhà Minh",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 13 (Đáp án gốc: D)
            new ARQuizQuestion
            {
                prompt = "Sau Chiến tranh thế giới thứ hai, hệ thống xã hội chủ nghĩa được xác lập với thắng lợi của cuộc cách mạng dân chủ nhân dân ở",
                optionA = "Đông Âu",
                optionB = "Cuba",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 14 (Đáp án gốc: A)
            new ARQuizQuestion
            {
                prompt = "Từ sau năm 1991, công cuộc xây dựng chủ nghĩa xã hội vẫn tiếp tục được duy trì và đẩy mạnh ở",
                optionA = "Ba Lan",
                optionB = "Trung Quốc",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 15 (Đáp án gốc: A)
            new ARQuizQuestion
            {
                prompt = "Luận cương chính trị (10/1930) của Đảng Cộng sản Đông Dương đã xác định lãnh đạo cách mạng là giai cấp nào sau đây?",
                optionA = "Công nhân",
                optionB = "Tư sản",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 16 (Đáp án gốc: C)
            new ARQuizQuestion
            {
                prompt = "Từ nửa sau thế kỉ XX, quốc gia nào sau đây ở khu vực Đông Bắc Á đã vươn lên trở thành một trong bốn “con rồng” của nền kinh tế châu Á?",
                optionA = "Nhật Bản",
                optionB = "Hàn Quốc",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 17 (Đáp án gốc: A)
            new ARQuizQuestion
            {
                prompt = "Năm 1999, Trung Quốc đã thu hồi chủ quyền đối với vùng lãnh thổ nào sau đây?",
                optionA = "Ma Cao",
                optionB = "Hồng Kông",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 18 (Đáp án gốc: A)
            new ARQuizQuestion
            {
                prompt = "Trong cuộc kháng chiến chống quân Tống (1075 - 1077), nhà Lý đã chủ động kết thúc chiến tranh bằng cách",
                optionA = "kí hòa ước đầu hàng",
                optionB = "rút quân về nước",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 19 (Đáp án gốc: D)
            new ARQuizQuestion
            {
                prompt = "Năm 2010, quốc gia nào sau đây ở châu Á vươn lên mạnh mẽ trở thành nền kinh tế lớn thứ hai thế giới?",
                optionA = "Trung Quốc",
                optionB = "Ai Cập",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 20 (Đáp án gốc: A)
            new ARQuizQuestion
            {
                prompt = "Năm 1949, nước nào sau đây ở châu Á lựa chọn con đường đi lên chủ nghĩa xã hội",
                optionA = "Cộng hòa Ai Cập",
                optionB = "Cộng hòa Nhân dân Trung Hoa",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 21 (Đáp án gốc: D)
            new ARQuizQuestion
            {
                prompt = "Kế sách nào sau đây được sử dụng trong cuộc kháng chiến chống quân Tống (1075- 1077)?",
                optionA = "“Tiên phát chế nhân”",
                optionB = "“Đánh nhanh, thắng nhanh”",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 22 (Đáp án gốc: C)
            new ARQuizQuestion
            {
                prompt = "Thắng lợi của sự kiện nào sau đây thành lập Chính quyền Xô viết trên toàn nước Nga rộng lớn?",
                optionA = "Cách mạng tháng Hai",
                optionB = "Cách mạng tháng Mười",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 23 (Đáp án gốc: D)
            new ARQuizQuestion
            {
                prompt = "Điền từ còn thiếu trong câu thơ sau đây? “Khi Nguyễn Huệ cưỡi voi vào cửa Bắc. …………... diệt quân Nguyên trên sông Bạch Đằng”.",
                optionA = "Hưng Đạo",
                optionB = "Lí Bí",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 24 (Đáp án gốc: C)
            new ARQuizQuestion
            {
                prompt = "Năm 1959, quốc gia nào sau đây đã lựa chọn con đường đi lên chủ nghĩa xã hội?",
                optionA = "Việt Nam",
                optionB = "Cu-ba",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 25 (Đáp án gốc: A)
            new ARQuizQuestion
            {
                prompt = "Việc mở rộng không gian địa lí của chủ nghĩa xã hội sau Chiến tranh thế giới thứ hai (1939-1945) trước hết diễn ra ở khu vực nào sau đây?",
                optionA = "Châu Âu",
                optionB = "Châu Phi",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 26 (Đáp án gốc: B)
            new ARQuizQuestion
            {
                prompt = "Tác phẩm Bình Ngô đại cáo được Nguyễn Trãi soạn thảo sau thắng lợi của",
                optionA = "khởi nghĩa Lý Bí",
                optionB = "khởi nghĩa Lam Sơn",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 27 (Đáp án gốc: C)
            new ARQuizQuestion
            {
                prompt = "Năm 2010, quốc gia nào sau đây vươn lên trở thành nền kinh tế lớn thứ hai thế giới?",
                optionA = "Trung Quốc",
                optionB = "Ấn Độ",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 28 (Đáp án gốc: B)
            new ARQuizQuestion
            {
                prompt = "Chiến thắng nào sau đây đã chấm dứt hoàn toàn tham vọng xâm chiếm Đại Việt của nhà Nguyên (1288)?",
                optionA = "Đông Bộ Đầu",
                optionB = "Bạch Đằng",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 29 (Đáp án gốc: B)
            new ARQuizQuestion
            {
                prompt = "Năm 1949, nước nào sau đây ở châu Á lựa chọn con đường đi lên chủ nghĩa xã hội?",
                optionA = "Cộng hòa Nhân dân Trung Hoa",
                optionB = "Liên Xô",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 30 (Đáp án gốc: A)
            new ARQuizQuestion
            {
                prompt = "Trong những năm 1949 - 1990, quốc gia nào sau đây đi lên xây dựng chủ nghĩa xã hội?",
                optionA = "Đan Mạch",
                optionB = "Cộng hòa Dân chủ Đức",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 31 (Đáp án gốc: B)
            new ARQuizQuestion
            {
                prompt = "Thế kỉ XIII, Trần Hưng Đạo chỉ huy quân dân Đại Việt giành thắng lợi lớn trong kháng chiến chống quân xâm lược nào sau đây?",
                optionA = "Quân Nguyên",
                optionB = "Quân Thanh",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 32 (Đáp án gốc: D)
            new ARQuizQuestion
            {
                prompt = "Cuộc kháng chiến chống quân Nam Hán thắng lợi (938) gắn liền với vai trò lãnh đạo của",
                optionA = "Quang Trung",
                optionB = "Ngô Quyền",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 33 (Đáp án gốc: D)
            new ARQuizQuestion
            {
                prompt = "Chính quyền Xô viết được thành lập ở nước Nga sau Cách mạng tháng Mười (1917) không đại diện cho giai cấp nào?",
                optionA = "Tư sản",
                optionB = "Binh lính",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 34 (Đáp án gốc: B)
            new ARQuizQuestion
            {
                prompt = "Trận quyết chiến trong cuộc kháng chiến chống quân xâm lược Tống thời Lý (1075 – 1077) là",
                optionA = "trận Bạch Đằng",
                optionB = "trận Như Nguyệt",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 35 (Đáp án gốc: C)
            new ARQuizQuestion
            {
                prompt = "Quốc gia nào sau đây ở châu Á lựa chọn đi lên xây dựng Chủ nghĩa xã hội?",
                optionA = "Trung Quốc",
                optionB = "Thái Lan",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 36 (Đáp án gốc: A)
            new ARQuizQuestion
            {
                prompt = "Chiến thắng Chi Lăng - Xương Giang (thế kỉ XV) gắn với cuộc khởi nghĩa nào sau đây?",
                optionA = "Khởi nghĩa Bà Triệu",
                optionB = "Khởi nghĩa Lam Sơn",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 37 (Đáp án gốc: C)
            new ARQuizQuestion
            {
                prompt = "Từ năm 2010, quốc gia nào sau đây có nền kinh tế đứng thứ hai thế giới?",
                optionA = "Trung Quốc",
                optionB = "Ấn Độ",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 38 (Đáp án gốc: D)
            new ARQuizQuestion
            {
                prompt = "Thắng lợi của quân dân Đại Việt trong ba lần kháng chiến chống quân xâm lược Mông - Nguyên (thế kỉ XIII) gắn liền với vương triều nào?",
                optionA = "Nhà Nguyễn",
                optionB = "Nhà Trần",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 39 (Đáp án gốc: C)
            new ARQuizQuestion
            {
                prompt = "Nhà Trần thực hiện kế “thanh dã” trong cuộc kháng chiến chống quân xâm lược nào sau đây?",
                optionA = "Quân Nguyên",
                optionB = "Quân Minh",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 40 (Đáp án gốc: D)
            new ARQuizQuestion
            {
                prompt = "Năm 1917, Cách mạng tháng Mười đã nổ ra ở nước nào sau đây?",
                optionA = "Đức",
                optionB = "Nga",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 41 (Đáp án gốc: B)
            new ARQuizQuestion
            {
                prompt = "Trong giai đoạn 1930-1940, Đảng Cộng sản Đông Dương duy trì liên lạc với tổ chức nào sau đây?",
                optionA = "Quốc tế Cộng sản",
                optionB = "Liên hợp quốc",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 42 (Đáp án gốc: C)
            new ARQuizQuestion
            {
                prompt = "Cuộc khởi nghĩa Hai Bà Trưng (năm 40) chống lại thế lực ngoại xâm nào sau đây?",
                optionA = "Nhà Thanh",
                optionB = "Nhà Đông Hán",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 43 (Đáp án gốc: B)
            new ARQuizQuestion
            {
                prompt = "Quốc gia nào sau đây là nước đầu tiên trên thế giới chọn con đường xây dựng chủ nghĩa xã hội?",
                optionA = "Liên Xô",
                optionB = "Ai Cập",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 44 (Đáp án gốc: A)
            new ARQuizQuestion
            {
                prompt = "Trận đánh tiêu biểu của quân dân nhà Trần trong cuộc kháng chiến chống quân Mông Cổ xâm lược (1258) là ở",
                optionA = "sông Bạch Đằng",
                optionB = "Đông Bộ Đầu",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 45 (Đáp án gốc: C)
            new ARQuizQuestion
            {
                prompt = "Vào thế kỉ XI, Lý Thường Kiệt lãnh đạo nhân dân Đại Việt tiến hành cuộc kháng chiến chống quân xâm lược nào sau đây?",
                optionA = "Tống",
                optionB = "Mông Cổ",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 46 (Đáp án gốc: C)
            new ARQuizQuestion
            {
                prompt = "Nhà Lý thực hiện kế sách \"Tiên phát chế nhân\" trong cuộc kháng chiến chống quân xâm lược nào sau đây?",
                optionA = "Quân Xiêm",
                optionB = "Quân Tống",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 47 (Đáp án gốc: B)
            new ARQuizQuestion
            {
                prompt = "Cuộc khởi nghĩa vũ trang tiêu biểu của nhân dân Việt Nam trong thời kì Bắc thuộc là",
                optionA = "Phùng Hưng",
                optionB = "Lam Sơn",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 48 (Đáp án gốc: C)
            new ARQuizQuestion
            {
                prompt = "Thắng lợi của quân dân Đại Việt trong ba lần kháng chiến Mông Nguyên (thế kỉ XIII) gắn liền với sự lãnh đạo của vương triều",
                optionA = "Hồ",
                optionB = "Trần",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 49 (Đáp án gốc: B)
            new ARQuizQuestion
            {
                prompt = "Phong trào Tây Sơn cuối thế kỉ XVIII đã đánh bại quân xâm lược nào sau đây?",
                optionA = "Quân Thanh",
                optionB = "Quân Nguyên",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 50 (Đáp án gốc: D)
            new ARQuizQuestion
            {
                prompt = "Sau năm 1991, quốc gia nào sau đây ở châu Á vẫn tiếp tục xây dựng chủ nghĩa xã hội?",
                optionA = "Hà Lan",
                optionB = "Trung Quốc",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 51 (Đáp án gốc: D)
            new ARQuizQuestion
            {
                prompt = "Năm 1288, quân dân nhà Trần giành thắng lợi ở",
                optionA = "sông Bạch Đằng",
                optionB = "Chi Lăng - Xương Giang",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 52 (Đáp án gốc: D)
            new ARQuizQuestion
            {
                prompt = "Trong những năm 1945-1949, chủ nghĩa xã hội",
                optionA = "mở rộng sang khu vực Mỹ La-tinh",
                optionB = "trở thành hệ thống thế giới",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 53 (Đáp án gốc: B)
            new ARQuizQuestion
            {
                prompt = "Sau Chiến tranh thế giới thứ hai, quốc gia Mỹ La-tinh nào sau đây tuyên bố đi theo con đường xã hội chủ nghĩa?",
                optionA = "Cu-ba",
                optionB = "Phần Lan",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 54 (Đáp án gốc: C)
            new ARQuizQuestion
            {
                prompt = "Một trong những nhân tố đưa tới sự ra đời của Đảng Cộng sản Việt Nam (đầu năm 1930) là",
                optionA = "phong trào Cần vương",
                optionB = "phong trào công nhân",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 55 (Đáp án gốc: C)
            new ARQuizQuestion
            {
                prompt = "Nguyên tắc nào sau đây thể hiện quan điểm nhất quán của Đảng và Nhà nước Việt Nam về chính sách dân tộc?",
                optionA = "Bình đẳng",
                optionB = "Kiểm soát",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 56 (Đáp án gốc: D)
            new ARQuizQuestion
            {
                prompt = "Triều đại nào dưới đây ở nước ta đã 3 lần tiến hành kháng chiến chống quân Mông - Nguyên xâm lược ở thế kỷ XIII?",
                optionA = "Nhà Lý",
                optionB = "Nhà Trần",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 57 (Đáp án gốc: D)
            new ARQuizQuestion
            {
                prompt = "Lãnh đạo cuộc kháng chiến chống quân Tống xâm lược năm 981 của nhân dân Đại Cồ Việt là",
                optionA = "Lê Hoàn",
                optionB = "Ngô Quyền",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 58 (Đáp án gốc: D)
            new ARQuizQuestion
            {
                prompt = "Năm 1922, quốc gia nào sau đây tham gia Liên bang Cộng hòa xã hội chủ nghĩa Xô viết?",
                optionA = "I-ran",
                optionB = "Nga",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 59 (Đáp án gốc: C)
            new ARQuizQuestion
            {
                prompt = "Sau khi thoát khỏi ách thống trị của chủ nghĩa thực dân, quốc gia nào sau đây lựa chọn con đường đi lên chủ nghĩa xã hội?",
                optionA = "Trung Quốc",
                optionB = "Mianma",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 60 (Đáp án gốc: C)
            new ARQuizQuestion
            {
                prompt = "Trong những năm 30 của thế kỉ XX, Đảng Cộng sản Đông Dương có sự liên lạc với tổ chức nào sau đây?",
                optionA = "Đông Á đồng minh",
                optionB = "Quốc tế Cộng sản",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 61 (Đáp án gốc: C)
            new ARQuizQuestion
            {
                prompt = "Năm 1924, Liên bang Cộng hoà xã hội chủ nghĩa Xô viết đã thông qua văn kiện nào sau đây?",
                optionA = "Ban Hiến pháp đầu tiên",
                optionB = "Chính sách Kinh tế mới",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 62 (Đáp án gốc: B)
            new ARQuizQuestion
            {
                prompt = "Sau Chiến tranh thế giới thứ hai, chủ nghĩa xã hội được mở rộng ở khu vực nào sau đây?",
                optionA = "Bắc Mĩ",
                optionB = "Châu Á",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 63 (Đáp án gốc: B)
            new ARQuizQuestion
            {
                prompt = "Trận quyết chiến chiến lược trong cuộc kháng chiến chống quân Nam Hán (năm 938) của Ngô Quyền diễn ra ở",
                optionA = "sông Bạch Đằng",
                optionB = "sông Như Nguyệt",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 64 (Đáp án gốc: B)
            new ARQuizQuestion
            {
                prompt = "Trong cuộc khởi nghĩa Lam Sơn (1418 - 1427), để tập hợp lực lượng, Lê Lợi đã tổ chức",
                optionA = "Hội nghị Diên Hồng",
                optionB = "Hội thề Lũng Nhai",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 65 (Đáp án gốc: B)
            new ARQuizQuestion
            {
                prompt = "Năm 179 TCN, nhân dân Âu Lạc đã tiến hành cuộc kháng chiến chống quân xâm lược",
                optionA = "Triệu",
                optionB = "Pháp",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 66 (Đáp án gốc: A)
            new ARQuizQuestion
            {
                prompt = "Sau Chiến tranh thế giới thứ hai, chủ nghĩa xã hội được mở rộng ở",
                optionA = "Bắc Phi",
                optionB = "Đông Âu",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 67 (Đáp án gốc: B)
            new ARQuizQuestion
            {
                prompt = "Lãnh đạo cuộc khởi nghĩa Lam Sơn (1418 - 1427) chống ách đô hộ của nhà Minh là",
                optionA = "Lê Lợi",
                optionB = "Ngô Quyền",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 68 (Đáp án gốc: A)
            new ARQuizQuestion
            {
                prompt = "Cuộc kháng chiến chống quân Nguyên của nhân dân Đại Việt (1287-1288) gắn liền với chiến thắng nào sau đây?",
                optionA = "Như Nguyệt",
                optionB = "Bạch Đằng",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 69 (Đáp án gốc: A)
            new ARQuizQuestion
            {
                prompt = "Ở Việt Nam, triều đại nào sau đây được thành lập để thực hiện nhiệm vụ kháng chiến bảo vệ nền độc lập non trẻ?",
                optionA = "Tiền Lê",
                optionB = "Âu Lạc",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 70 (Đáp án gốc: A)
            new ARQuizQuestion
            {
                prompt = "Nhà nước dân chủ nhân dân được thành lập đầu tiên ở Đông Âu là?",
                optionA = "Liên Xô",
                optionB = "Ba Lan",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 71 (Đáp án gốc: D)
            new ARQuizQuestion
            {
                prompt = "Vào thế kỉ I, khởi nghĩa Hai Bà Trưng chống quân xâm lược",
                optionA = "Đông Hán",
                optionB = "Nam Tống",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 72 (Đáp án gốc: D)
            new ARQuizQuestion
            {
                prompt = "Lĩnh vực trọng tâm công cuộc cải cách, mở cửa ở Trung Quốc (từ tháng 12 - 1978) là",
                optionA = "quân sự",
                optionB = "kinh tế",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 73 (Đáp án gốc: C)
            new ARQuizQuestion
            {
                prompt = "Chiến thắng Chi Lăng - Xương Giang (thế kỉ XV) gắn với cuộc khởi nghĩa nào sau đây?",
                optionA = "Khởi nghĩa Lam Sơn",
                optionB = "Khởi nghĩa Phùng Hưng",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 74 (Đáp án gốc: C)
            new ARQuizQuestion
            {
                prompt = "Cách mạng tháng Hai năm 1917 ở Nga đã lật đổ",
                optionA = "chính quyền Xô viết",
                optionB = "phong kiến Nga hoàng",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 75 (Đáp án gốc: A)
            new ARQuizQuestion
            {
                prompt = "Năm 1418, khởi nghĩa Lam Sơn bùng nổ nhằm chống lại quân xâm lược nào sau đây?",
                optionA = "Quân Minh",
                optionB = "Quân Thanh",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 76 (Đáp án gốc: C)
            new ARQuizQuestion
            {
                prompt = "Năm 1917, cuộc cách mạng nào ở nước Nga đã lật đổ Chính phủ lâm thời của giai cấp tư sản?",
                optionA = "Cách mạng tháng Hai",
                optionB = "Cách mạng tháng Mười",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 77 (Đáp án gốc: B)
            new ARQuizQuestion
            {
                prompt = "Năm 1258, quân dân Đại Việt đã đánh bại cuộc xâm lược của thế lực nào sau đây?",
                optionA = "Quân Mông Cổ",
                optionB = "Quân Minh",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 78 (Đáp án gốc: C)
            new ARQuizQuestion
            {
                prompt = "Từ năm 1976, quốc gia nào sau đây ở châu Á đi theo con đường chủ nghĩa xã hội?",
                optionA = "Thụy Điển",
                optionB = "Việt Nam",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 79 (Đáp án gốc: C)
            new ARQuizQuestion
            {
                prompt = "Năm 938, Ngô Quyền đã lựa chọn địa điểm nào để tiến hành trận quyết chiến chiến lược chống quân Nam Hán?",
                optionA = "Sông Bạch Đằng",
                optionB = "Bến Đông Bộ Đầu",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 80 (Đáp án gốc: A)
            new ARQuizQuestion
            {
                prompt = "Đến đầu thập niên 60 của thế kỉ XX, quốc gia nào sau đây ở khu vực Mĩ La-tinh bước vào thời kì xây dựng xã hội chủ nghĩa?",
                optionA = "Tiệp Khắc",
                optionB = "Cu-ba",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 81 (Đáp án gốc: C)
            new ARQuizQuestion
            {
                prompt = "Cuộc kháng chiến chống quân Thanh thắng lợi 1789 gắn liền với vai trò lãnh đạo của",
                optionA = "Quang Trung",
                optionB = "Hai Bà Trưng",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 82 (Đáp án gốc: B)
            new ARQuizQuestion
            {
                prompt = "Từ sau năm 1991 đến nay, một số nước ở khu vực nào sau đây vẫn kiên định con đường đi lên chủ nghĩa xã hội?",
                optionA = "Đông Âu",
                optionB = "Châu Á",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 83 (Đáp án gốc: B)
            new ARQuizQuestion
            {
                prompt = "Trong những năm 1945-1949, chủ nghĩa xã hội đã",
                optionA = "trở thành hệ thống thế giới",
                optionB = "được xác lập ở nước Nga",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 84 (Đáp án gốc: A)
            new ARQuizQuestion
            {
                prompt = "Hiến pháp Liên Xô năm 1924 ghi nhận việc hợp tác của các nước Cộng hòa Xô viết thành một nhà nước Liên bang dựa trên cơ sở",
                optionA = "bắt buộc",
                optionB = "tự nguyện",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 85 (Đáp án gốc: C)
            new ARQuizQuestion
            {
                prompt = "Trong cuộc kháng chiến chống quân Xiêm (1785), nghĩa quân Tây Sơn đã giành chiến thắng",
                optionA = "Rạch Gầm - Xoài Mút",
                optionB = "Tây Kết, Hàm Tử",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 86 (Đáp án gốc: C)
            new ARQuizQuestion
            {
                prompt = "Cuộc khởi nghĩa Lam Sơn (1418 - 1427) thắng lợi đã lật đổ ách thống trị của nhà",
                optionA = "Đường",
                optionB = "Minh",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 87 (Đáp án gốc: A)
            new ARQuizQuestion
            {
                prompt = "Chủ nghĩa xã hội được mở rộng ở châu Á sau thắng lợi của cuộc cách mạng ở quốc gia nào sau đây?",
                optionA = "Trung Quốc",
                optionB = "Nhật Bản",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 88 (Đáp án gốc: B)
            new ARQuizQuestion
            {
                prompt = "Năm 1975, quốc gia nào sau đây ở Đông Nam Á đi lên xây dựng chủ nghĩa xã hội?",
                optionA = "Thái Lan",
                optionB = "Lào",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 89 (Đáp án gốc: A)
            new ARQuizQuestion
            {
                prompt = "Trận quyết chiến chiến lược trong cuộc kháng chiến chống quân Mông Cổ thời Trần (1258) diễn ra tại",
                optionA = "Đông Bộ Đầu",
                optionB = "Ngọc Hồi-Đống Đa",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 90 (Đáp án gốc: B)
            new ARQuizQuestion
            {
                prompt = "Trận quyết chiến của quân dân nhà Trần trong cuộc kháng chiến chống quân Mông Cổ (1258) diễn ra tại",
                optionA = "Rạch Gầm-Xoài Mút",
                optionB = "Bình Lệ Nguyên",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 91 (Đáp án gốc: A)
            new ARQuizQuestion
            {
                prompt = "Năm 1961, quốc gia nào sau đây ở khu vực Mỹ La-tinh bước vào thời kì xây dựng chủ nghĩa xã hội?",
                optionA = "Cu-ba",
                optionB = "Ấn Độ",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 92 (Đáp án gốc: D)
            new ARQuizQuestion
            {
                prompt = "Mở đầu quá trình đấu tranh giành lại độc lập, tự chủ của người Việt trong thời kì Bắc thuộc là cuộc khởi nghĩa của",
                optionA = "Bà Triệu",
                optionB = "Hai Bà Trưng",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 93 (Đáp án gốc: B)
            new ARQuizQuestion
            {
                prompt = "Sự ra đời của quốc gia nào sau đây đã góp phần mở rộng không gian địa lí của chủ nghĩa xã hội ở khu vực Mỹ La-tinh?",
                optionA = "Cu-ba",
                optionB = "Mê-hi-cô",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 94 (Đáp án gốc: C)
            new ARQuizQuestion
            {
                prompt = "Từ năm 1075 - 1077, quân dân Đại Việt đã tổ chức kháng chiến chống quân xâm lược nào sau đây?",
                optionA = "Nguyên",
                optionB = "Tống",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 95 (Đáp án gốc: B)
            new ARQuizQuestion
            {
                prompt = "Đầu thế kỉ VI, cuộc khởi nghĩa do Lý Bí lãnh đạo chống lại thế lực ngoại xâm nào sau đây?",
                optionA = "Nhà Lương",
                optionB = "Nhà Hán",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 96 (Đáp án gốc: D)
            new ARQuizQuestion
            {
                prompt = "Đầu thế kỉ VI, cuộc khởi nghĩa do Lý Bí lãnh đạo chống lại thế lực ngoại xâm nào sau đây?",
                optionA = "Nhà Đường",
                optionB = "Nhà Lương",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 97 (Đáp án gốc: C)
            new ARQuizQuestion
            {
                prompt = "Năm 1917, nhân dân Nga thực hiện nhiệm vụ nào sau đây?",
                optionA = "Thành lập Chính phủ Xô viết",
                optionB = "Chống chủ nghĩa phát xít",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 98 (Đáp án gốc: C)
            new ARQuizQuestion
            {
                prompt = "Cuộc khởi nghĩa Phùng Hưng (khoảng năm 776) chống lại chính quyền cai trị của",
                optionA = "nhà Minh",
                optionB = "nhà Đường",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 99 (Đáp án gốc: D)
            new ARQuizQuestion
            {
                prompt = "Trong thế kỉ XV, quân dân Đại Việt tiến hành kháng chiến chống quân xâm lược nào sau đây?",
                optionA = "Quân Minh",
                optionB = "Quân Thanh",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 100 (Đáp án gốc: B)
            new ARQuizQuestion
            {
                prompt = "Từ năm 2010, quốc gia nào sau đây trở thành nền kinh tế lớn thứ hai thế giới?",
                optionA = "Nga",
                optionB = "Trung Quốc",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 101 (Đáp án gốc: A)
            new ARQuizQuestion
            {
                prompt = "Thắng lợi của ba lần kháng chiến chống quân xâm lược Mông Nguyên ở thế kỉ XIII gắn liền với sự lãnh đạo của vương triều nào?",
                optionA = "Nhà Trần",
                optionB = "Nhà Lý",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 102 (Đáp án gốc: D)
            new ARQuizQuestion
            {
                prompt = "Sau Chiến tranh thế giới thứ hai, quốc gia nào sau đây ở châu Á lựa chọn đi theo con đường xã hội chủ nghĩa?",
                optionA = "Nhật Bản",
                optionB = "Trung Quốc",
                correct = ARQuizAnswer.B
            },
            // Lịch sử 12 — Câu 103 (Đáp án gốc: A)
            new ARQuizQuestion
            {
                prompt = "Chiến thắng Ngọc Hồi - Đống Đa xuân Kỉ Dậu (1789) gắn liền với vai trò chỉ huy của",
                optionA = "Quang Trung",
                optionB = "Bà Triệu",
                correct = ARQuizAnswer.A
            },
            // Lịch sử 12 — Câu 104 (Đáp án gốc: A)
            new ARQuizQuestion
            {
                prompt = "Trong những năm 1944 - 1945, quốc gia nào sau đây ở Đông Âu thành lập chính quyền dân chủ nhân dân?",
                optionA = "Iran",
                optionB = "Ba Lan",
                correct = ARQuizAnswer.B
            },
        };

        private static int[] shuffledIndices;
        private static int deckCursor;

        public static int Count => Questions.Length;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            shuffledIndices = null;
            deckCursor = 0;
        }

        public static ARQuizQuestion NextQuestion()
        {
            if (shuffledIndices == null || shuffledIndices.Length != Questions.Length || deckCursor >= shuffledIndices.Length)
            {
                ReshuffleDeck();
            }

            int idx = shuffledIndices[deckCursor++];
            return Questions[idx];
        }

        public static ARQuizQuestion GetByIndex(int index)
        {
            if (index < 0) index = 0;
            return Questions[index % Questions.Length];
        }

        private static void ReshuffleDeck()
        {
            int previousLast = shuffledIndices != null && shuffledIndices.Length > 0 && deckCursor > 0
                ? shuffledIndices[shuffledIndices.Length - 1]
                : -1;

            if (shuffledIndices == null || shuffledIndices.Length != Questions.Length)
            {
                shuffledIndices = new int[Questions.Length];
                for (int i = 0; i < Questions.Length; i++)
                {
                    shuffledIndices[i] = i;
                }
            }

            for (int i = shuffledIndices.Length - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                int tmp = shuffledIndices[i];
                shuffledIndices[i] = shuffledIndices[j];
                shuffledIndices[j] = tmp;
            }

            if (shuffledIndices.Length > 1 && previousLast >= 0 && shuffledIndices[0] == previousLast)
            {
                int tmp = shuffledIndices[0];
                shuffledIndices[0] = shuffledIndices[1];
                shuffledIndices[1] = tmp;
            }

            deckCursor = 0;
        }
    }
}
