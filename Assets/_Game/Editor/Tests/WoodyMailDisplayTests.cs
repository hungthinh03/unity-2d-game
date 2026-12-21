using NordicPlatformer.Core;
using NUnit.Framework;

namespace NordicPlatformer.Editor.Tests
{
    public sealed class WoodyMailDisplayTests
    {
        [Test]
        public void DisplayBody_StripsDuplicateFirstLine_WhenBodyStartsWithTitle()
        {
            var mail = new WoodyMail
            {
                id = "aio-1",
                loai = "thongbao",
                tieude = "Thông báo bảo trì",
                noidung = "Thông báo bảo trì\nHệ thống bảo trì lúc 22h"
            };

            Assert.That(mail.DisplayBody, Is.EqualTo("Hệ thống bảo trì lúc 22h"));
        }

        [Test]
        public void DisplayBody_StripsDuplicateFirstLine_WithCrLfAndBlankLines()
        {
            var mail = new WoodyMail
            {
                id = "aio-2",
                loai = "thuong",
                tieude = "Quà tặng tuần mới",
                noidung = "Quà tặng tuần mới\r\n\r\nNhận 50 xu ngay!"
            };

            Assert.That(mail.DisplayBody, Is.EqualTo("Nhận 50 xu ngay!"));
        }

        [Test]
        public void DisplayBody_ReturnsEmpty_WhenSingleLineEqualsTitle()
        {
            var mail = new WoodyMail
            {
                id = "aio-3",
                loai = "thongbao",
                tieude = "Chào mừng người chơi",
                noidung = "Chào mừng người chơi"
            };

            Assert.That(mail.DisplayBody, Is.EqualTo(""));
        }

        [Test]
        public void DisplayBody_KeepsFullBody_WhenTitleIsSeparate()
        {
            var mail = new WoodyMail
            {
                id = "aio-4",
                loai = "goiy",
                tieude = "Mẹo vượt ải",
                noidung = "Dòng 1 nội dung\nDòng 2 nội dung"
            };

            Assert.That(mail.DisplayBody, Is.EqualTo("Dòng 1 nội dung\nDòng 2 nội dung"));
        }

        [Test]
        public void DisplayBody_KeepsFullBody_WhenTitleWasTruncated()
        {
            const string longLine = "Đây là một dòng thông báo rất dài vượt quá giới hạn bốn mươi tám ký tự của tiêu đề";
            var mail = new WoodyMail
            {
                id = "aio-5",
                loai = "thongbao",
                tieude = "Đây là một dòng thông báo rất dài vượt quá giới…",
                noidung = longLine + "\nDòng 2"
            };

            Assert.That(mail.DisplayBody, Is.EqualTo(longLine + "\nDòng 2"));
        }
    }
}
