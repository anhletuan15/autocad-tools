(defun c:COLNUM ( / pre start sel en p lst doc ms th ah ld pts idx ml n p0 pk off e k)
  (vl-load-com)
  ;; ---- Cấu hình (mm trên giấy, tự nhân theo annotation scale) ----
  (setq th 2.0)     ; chiều cao chữ
  (setq ah 2.0)     ; kích thước mũi tên
  (setq ld 4.0)     ; landing distance (đoạn ngang)

  ;; Tiền tố và số bắt đầu
  (setq pre (getstring T "\nNhập tiền tố <P>: "))
  (if (= pre "") (setq pre "P"))
  (setq start (getint "\nSố bắt đầu <1>: "))
  (if (not start) (setq start 1))

  ;; Pick lần lượt các circle
  (setq lst nil k start)
  (while (setq sel (entsel (strcat "\nPick circle cho " pre (itoa k) " (Enter để kết thúc): ")))
    (setq en (car sel))
    (if (= (cdr (assoc 0 (entget en))) "CIRCLE")
      (progn
        (setq p (trans (cdr (assoc 10 (entget en))) en 0))
        (if (vl-some '(lambda (q) (< (distance q p) 1.0)) lst)
          (prompt "\nCột này đã chọn rồi (trùng tâm), bỏ qua.")
          (progn
            (setq lst (append lst (list p)))   ; giữ đúng thứ tự pick
            (redraw en 3)                      ; highlight
            (setq k (1+ k)))))
      (prompt "\nĐối tượng không phải circle.")))

  (if lst
    (progn
      ;; Điểm stretch, rubber-band từ cột đầu tiên
      (setq p0 (car lst))
      (if (setq pk (getpoint (trans p0 0 1) "\nSpecify stretch point: "))
        (progn
          (setq pk  (trans pk 1 0)
                off (mapcar '- pk p0))
          (setq doc (vla-get-activedocument (vlax-get-acad-object))
                ms  (vla-get-modelspace doc)
                n start)

          (vla-startundomark doc)
          (foreach p lst
            (setq e (mapcar '+ p off))
            (setq pts (vlax-make-safearray vlax-vbdouble '(0 . 5)))
            (vlax-safearray-fill pts
              (list (car p) (cadr p) (caddr p)
                    (car e) (cadr e) (caddr e)))
            (setq ml (vla-addmleader ms pts 'idx))

            (vl-catch-all-apply 'vla-put-textheight    (list ml th))
            (vl-catch-all-apply 'vla-put-arrowheadsize (list ml ah))
            (vl-catch-all-apply 'vla-put-dogleglength  (list ml ld))
            (vl-catch-all-apply 'vla-put-landinggap    (list ml 1.0))

            (vla-put-textstring ml (strcat pre (itoa n)))
            (setq n (1+ n)))
          (vla-endundomark doc)
          (prompt (strcat "\nĐã tạo " (itoa (length lst)) " multileader: "
                          pre (itoa start) " -> " pre (itoa (1- n)) ".")))))
    (prompt "\nChưa chọn đối tượng nào."))

  (redraw) ; bỏ highlight
  (princ))