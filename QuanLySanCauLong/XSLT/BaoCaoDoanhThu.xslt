<?xml version="1.0" encoding="UTF-8"?>
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="html" encoding="UTF-8" indent="yes"/>
  <xsl:decimal-format name="vi" decimal-separator="," grouping-separator="."/>
  <xsl:param name="Ma" select="''"/>
  <xsl:param name="BoLoc" select="''"/>
  <xsl:param name="CoSo" select="''"/>
  <xsl:param name="LapLuc" select="''"/>
  <xsl:param name="TrinhDien" select="false()"/>
  <xsl:param name="TieuDe" select="'Chứng từ nội bộ'"/>
  <xsl:template match="/">
    <xsl:variable name="rows" select="/DanhSachBaoCaoDoanhThu/BaoCaoDoanhThu[$Ma='' or Ky=$Ma]"/>
    <html lang="vi"><head><meta charset="utf-8"/><meta name="viewport" content="width=device-width,initial-scale=1"/>
      <title>Báo cáo doanh thu</title><style>
      @page { size:A4; margin:13mm } * {box-sizing:border-box} body {background:#f1f5f9;color:#1e293b;font:14px 'Segoe UI',sans-serif;margin:0}
      main {background:#fff;max-width:1120px;margin:32px auto;padding:32px;border:1px solid #d2e2d8;border-top:6px solid #065f46;border-radius:14px}
      h1 {font-size:30px;margin:.2em 0 .4em} header p {color:#426755;margin:0} .scroll {overflow:auto;margin-top:20px}
      table {border-collapse:collapse;width:100%} th,td {text-align:left;padding:10px 8px;vertical-align:top;border-bottom:1px solid #d7e5dc}
      th {background:#e6f1eb;color:#1b4c39} tr:nth-child(even) {background:#f7faf8} .pill {color:#065f46}
      .total {text-align:right;padding:12px;background:#e6f1eb} strong {font-size:1.2em;margin-left:12px}
      @media print {body {background:white;font-size:10px} main {margin:0;padding:0;border:0} .scroll {overflow:visible} th,td {padding:4px;overflow-wrap:anywhere} tr {break-inside:avoid}}
      .brand{color:#065F46;font-weight:700;margin-bottom:12px;display:flex;gap:8px;align-items:center}
    .court-logo{display:inline-block;width:24px;height:13px;border:2px solid #065F46;background:linear-gradient(to right,white 46%,#065F46 46%,#065F46 54%,white 54%)}
    header .profile{color:#78350f;background:#fff7ed;padding:6px 10px;display:inline-block;margin:0 0 8px}
    footer{color:#64748b;font-size:12px;border-top:1px solid #e2e8f0;margin-top:20px;padding-top:8px}
    </style></head>
      <body><main><header><div class="brand"><span class="court-logo" aria-hidden="true"></span>Quản lý sân cầu lông</div>
    <xsl:if test="$TrinhDien"><p class="profile">Dữ liệu tổng hợp phục vụ trình diễn đồ án</p></xsl:if><p><xsl:value-of select="$CoSo"/></p><p>Lập lúc <xsl:value-of select="$LapLuc"/></p><h1>Báo cáo doanh thu</h1><xsl:if test="$BoLoc!=''"><p><xsl:value-of select="$BoLoc"/></p></xsl:if><p><xsl:value-of select="count($rows)"/> bản ghi<xsl:if test="$Ma!=''"> · <xsl:value-of select="$Ma"/></xsl:if></p></header>
        <xsl:choose><xsl:when test="count($rows)=0"><p>Không có dữ liệu phù hợp.</p></xsl:when>
        <xsl:otherwise><div class="scroll"><table><thead><tr><th scope="col">Kỳ thống kê</th><th scope="col">Lượt đặt hợp lệ</th><th scope="col">Lượt hủy</th><th scope="col">Hóa đơn</th><th scope="col">Doanh thu</th></tr></thead><tbody>
          <xsl:for-each select="$rows"><xsl:sort select="Ky"/><tr><td><xsl:value-of select="Ky"/></td><td><xsl:value-of select="LuotDat"/></td><td><xsl:value-of select="LuotHuy"/></td><td><xsl:value-of select="SoHoaDon"/></td><td><xsl:value-of select="format-number(DoanhThu,'#.##0','vi')"/> đ</td></tr></xsl:for-each>
        </tbody></table></div><p class="total">Tổng cộng <strong><xsl:value-of select="format-number(sum($rows/DoanhThu),'#.##0','vi')"/> đ</strong></p></xsl:otherwise></xsl:choose>
      <footer>Quản lý sân cầu lông · Báo cáo nội bộ</footer></main></body></html>
  </xsl:template>
</xsl:stylesheet>
