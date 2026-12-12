(defun c:VPR (/ ss i ent entData vpID targetLayer center width height halfW halfH p1 p2 p3 p4)
  (vl-load-com)
  (setq targetLayer "Ney-Caché-Verborgen")

  ;; 1. Kiểm tra layer target
  (if (not (tblsearch "LAYER" targetLayer))
    (progn
      (alert (strcat "Cảnh báo: Không tìm thấy layer '" targetLayer "'!"))
      (exit)
    )
  )

  ;; 2. Kiểm tra/Tạo layer DEFPOINTS
  (if (not (tblsearch "LAYER" "DEFPOINTS"))
    (command "-LAYER" "M" "DEFPOINTS" "P" "N" "" "")
  )

  ;; 3. Chọn các Viewport
  (princ "\nQuét chọn các khung Viewport cần bo viền: ")
  (setq ss (ssget '((0 . "VIEWPORT"))))
  
  (if ss
    (progn
      (setq i 0)
      (repeat (sslength ss)
        (setq ent (ssname ss i))
        (setq entData (entget ent))
        
        ;; Lấy ID của Viewport thông qua mã nhóm 68
        (setq vpID (cdr (assoc 68 entData)))
        
        ;; Bỏ qua viewport tổng (Viewport ID = 1)
        (if (/= vpID 1)
          (progn
            ;; Đẩy viewport sang DEFPOINTS
            (command "CHPROP" ent "" "LA" "DEFPOINTS" "")
            
            ;; Lấy tọa độ tâm, chiều rộng, chiều cao qua DXF
            (setq center (cdr (assoc 10 entData))
                  width  (cdr (assoc 40 entData))
                  height (cdr (assoc 41 entData))
                  halfW  (/ width 2.0)
                  halfH  (/ height 2.0)
                  
                  p1 (list (- (car center) halfW) (- (cadr center) halfH) 0.0)
                  p2 (list (+ (car center) halfW) (- (cadr center) halfH) 0.0)
                  p3 (list (+ (car center) halfW) (+ (cadr center) halfH) 0.0)
                  p4 (list (- (car center) halfW) (+ (cadr center) halfH) 0.0)
            )
            
            ;; Vẽ Polyline
            (entmake
              (list
                '(0 . "LWPOLYLINE")
                '(100 . "AcDbEntity")
                '(100 . "AcDbPolyline")
                '(90 . 4)
                '(70 . 1)
                (cons 8 targetLayer)
                (cons 10 (list (car p1) (cadr p1)))
                (cons 10 (list (car p2) (cadr p2)))
                (cons 10 (list (car p3) (cadr p3)))
                (cons 10 (list (car p4) (cadr p4)))
              )
            )
          )
        )
        (setq i (1+ i))
      )
      (princ "\n--- THÀNH CÔNG --- Đã xử lý xong!")
    )
    (princ "\nKhông có Viewport nào được chọn.")
  )
  (princ)
)