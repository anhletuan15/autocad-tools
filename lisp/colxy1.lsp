(defun c:COLXY ( / ss i en p lst doc ms prec th ah ld pts idx ml pc n p0 pk off e)
  (vl-load-com)
  ;; ---- Cấu hình (mm trên giấy, tự nhân theo annotation scale) ----
  (setq th 2.0)     ; chiều cao chữ
  (setq ah 2.0)     ; kích thước mũi tên
  (setq ld 4.0)     ; landing distance (đoạn ngang)
  (setq prec 3)     ; số chữ số thập phân

  (prompt "\nChọn các circle của cột: ")
  (if (setq ss (ssget '((0 . "CIRCLE"))))
    (progn
      ;; Lấy tâm, loại trùng (các vòng đồng tâm chỉ tính 1 lần), sắp theo X tăng dần
      (setq i 0 lst nil)
      (repeat (sslength ss)
        (setq en (ssname ss i)
              p  (trans (cdr (assoc 10 (entget en))) en 0))
        (if (not (vl-some '(lambda (q) (< (distance q p) 1.0)) lst))
          (setq lst (cons p lst)))
        (setq i (1+ i)))
      (setq lst (vl-sort lst '(lambda (a b) (< (car a) (car b)))))

      ;; Chọn stretch point, rubber-band từ cột đầu tiên
      (setq p0 (car lst))
      (if (setq pk (getpoint (trans p0 0 1) "\nSpecify stretch point: "))
        (progn
          (setq pk  (trans pk 1 0)                       ; UCS -> WCS
                off (mapcar '- pk p0))                   ; độ lệch so với cột đầu

          (setq doc (vla-get-activedocument (vlax-get-acad-object))
                ms  (vla-get-modelspace doc)
                n 0)

          (vla-startundomark doc)
          (foreach p lst
            (setq e (mapcar '+ p off))                   ; khúc gấp của leader
            (setq pts (vlax-make-safearray vlax-vbdouble '(0 . 5)))
            (vlax-safearray-fill pts
              (list (car p) (cadr p) (caddr p)
                    (car e) (cadr e) (caddr e)))
            (setq ml (vla-addmleader ms pts 'idx))

            (vl-catch-all-apply 'vla-put-textheight    (list ml th))
            (vl-catch-all-apply 'vla-put-arrowheadsize (list ml ah))
            (vl-catch-all-apply 'vla-put-dogleglength  (list ml ld))
            (vl-catch-all-apply 'vla-put-landinggap    (list ml 1.0))

            (setq pc (trans p 0 1))                      ; toạ độ theo UCS hiện hành
            (vla-put-textstring ml
              (strcat "X=" (rtos (car pc) 2 prec)
                      "\\PY=" (rtos (cadr pc) 2 prec)))
            (setq n (1+ n)))
          (vla-endundomark doc)

          (prompt (strcat "\nĐã tạo " (itoa n) " multileader."))))))
  (princ))