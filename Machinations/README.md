# Neon Ascent — Machinations v3 (Shield)

Chạy `Copy-NeonAscent.cmd` để làm mới timestamp và chép đúng nội dung vào clipboard, chọn canvas Machinations rồi Ctrl+V **trong vòng 10 phút**. Chạy lại tệp copy khi cần dùng lần sau. Chỉ mở `.txt` và copy thủ công sẽ không làm mới timestamp. Thay sơ đồ cũ để tránh chạy đồng thời hai mô hình. XML là bản giải mã của cùng nội dung.

## Nguyên nhân lỗi paste đã xác định

Bộ đọc clipboard của Machinations kiểm tra `Date.now() - Number(nodes.timestamp) >= 600000` và từ chối nếu dữ liệu đã cũ ít nhất 10 phút. Bản trước giữ timestamp của mẫu gốc nên hết hạn dù XML/Base64 vẫn hợp lệ. Bản mẫu người dùng gửi lại còn mới nên paste được. `build-diagram.ps1` hiện ghi timestamp mới khi tạo; `Copy-NeonAscent.ps1` làm mới timestamp mỗi lần copy mà không thay đổi các thành phần diagram.

## Phần đã bổ sung

- **Shield chặn đúng một va chạm và không hết hạn theo thời gian.** Bắt đầu lượt chơi với 0 shield, giữ tối đa 1 shield. Đây là mechanic mới của mô hình; mã Unity hiện chưa có shield.
- Nhánh leo an toàn đi qua Gate tìm shield: 10% nhặt shield, 90% không nhặt. Vì nhánh an toàn chiếm 60%, xác suất nhặt shield tổng thể là 6%/bước. Đây là thông số đề xuất để cân bằng. Các xác suất gặp Crawler/địch bay giữ nguyên.
- Nhặt shield kích hoạt Source cấp một token vào Pool `SHIELD`, capacity=1. Nếu đang giữ shield, nhặt thêm không tích lũy và không tăng thời gian.
- Mọi nhánh va chạm chuyển vào `Collision attempts`, rồi kích hoạt Drain `Collision: consume exactly 1 shield` (Passive, Pull All).
- Drain lấy được 1 shield: kích hoạt nhánh `Shield blocked the hit`, tăng bộ đếm số lần chặn và tiếp tục chơi. Combo Perfect reset, điểm đã kiếm được giữ nguyên. Không thưởng điểm nhặt hoặc dùng shield.
- Drain không lấy được shield: Reverse Trigger `!` kích hoạt `No shield: fatal hit`, chuyển vào Pool va chạm chết rồi Game Over. Không có thời gian bất tử sau khi shield vỡ; va chạm tiếp theo cần shield mới.
- Pool `Current Perfect combo` nhận một token mỗi lần né Perfect.
- Register `Perfect bonus for current combo` tính `100+50*min(2,max(0,combo-1))` sau khi nhận token. Kết quả ghi đè (`=`) lưu lượng từ nguồn thưởng vào Pool điểm Perfect.
- Nhánh `Normal dodge` kích hoạt Drain thụ động hút `all` token của combo. Điểm đã kiếm được vẫn nằm trong Pool điểm riêng.
- Leo an toàn và diệt địch bay không kích hoạt Drain, nên giữ combo.
- Register tốc độ tính `min(5,3*pow(1.03,height/100))`, ghi đè (`=`) lượng độ cao tăng mỗi bước. Liên kết này cho phép tài nguyên thập phân.
- Tổng điểm vẫn là `floor(height)*10+perfect+combat`, diệt địch bay vẫn +75.

## Các bước kiểm tra trên website

Chưa chạy thử bằng tài khoản Machinations. Đã kiểm tra XML, Base64, ID, đích liên kết và tổng xác suất Gate tại máy.

Đã đối chiếu mã giao diện công khai: kiểu ghi đè là `formulaType="modify-value"` với `formulaTypeParams="overwrite"`. Bản trước cũng dùng kiểu `modifier` không hợp lệ; bản sửa đã dùng đúng kiểu. Nguyên nhân đã xác định khiến clipboard bị từ chối là timestamp hết hạn; danh sách resources không bắt buộc khi chỉ dùng tài nguyên chuẩn Graphite. Sau khi paste, hai liên kết nét đứt từ Register vào mũi tên tài nguyên cần hiển thị `=` (overwrite), và liên kết từ Pool combo tới Drain cần hiển thị `all`.

Các tình huống nghiệm thu:

| Tình huống shield | Kết quả kỳ vọng |
|---|---|
| Chưa nhặt shield, nhận va chạm | Game Over |
| Nhặt shield, chờ nhiều bước an toàn | Vẫn giữ 1 shield |
| Đang có shield, nhặt thêm | Vẫn giữ tối đa 1 shield |
| Có shield, nhận một va chạm | Shield về 0, tiếp tục chơi, combo về 0, giữ điểm |
| Sau khi shield vỡ, va chạm tiếp mà chưa nhặt lại | Game Over |
| Shield vỡ, nhặt shield mới rồi va chạm | Đỡ được thêm một lần |

Shield kiểm tra bằng Drain và [Reverse Trigger](https://machinations.io/docs/triggers) để xử lý thiếu tài nguyên; không dùng điều kiện `shield==0` sau khi tiêu hao vì sẽ khiến cú đỡ thành công cũng bị hiểu nhầm là chết.

| Chuỗi sự kiện | Combo cuối | Tổng thưởng Perfect |
|---|---:|---:|
| Perfect, Perfect, Perfect, Perfect | 4 | 650 |
| Perfect, né thường Crawler, Perfect | 1 | 200 |
| Perfect, leo an toàn, Perfect | 2 | 250 |
| Perfect, diệt địch bay, Perfect | 2 | 250 (thêm 75 điểm diệt địch riêng) |

Quan sát thưởng Perfect đầu tiên phải +100, lần thứ hai +150, lần thứ ba trở đi +200; nếu lệch một bậc cần kiểm tra thứ tự cập nhật Register/Trigger trên website.

Tốc độ kỳ vọng: 0 m → 3 m/s; 100 m → 3.09 m/s; 1000 m → khoảng 4.031749 m/s; từ khoảng 1728.2 m đạt trần 5 m/s.

## Giới hạn mô phỏng

Một bước bằng 1 giây, trong khi Unity tích phân qua FixedUpdate, vì vậy độ cao và điểm theo thời gian chỉ xấp xỉ. Công thức tốc độ và mức thưởng dựa trên mã/config hiện tại. Xác suất gặp địch 60/25/15%, né 90%, Perfect 30% trong các lần né thành công và diệt địch 80% vẫn là giả định. Chưa mô phỏng chi tiết việc một cơ hội Perfect có hợp lệ hay không, tần suất sinh địch theo độ cao hoặc nhiều địch trong cùng giây.

Tài liệu tham khảo: [Registers](https://machinations.io/docs/registers), [ví dụ reset Perfect bằng Drain](https://machinations.io/docs/balancing-difficulty-score), [State Connections](https://machinations.io/docs/state-connections).
