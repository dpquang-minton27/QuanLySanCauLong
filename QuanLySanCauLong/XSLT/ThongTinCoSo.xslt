<?xml version="1.0" encoding="UTF-8"?>
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
<xsl:output method="html" encoding="UTF-8"/>
<xsl:param name="Ma" select="''"/>
<xsl:param name="CoSo" select="''"/>
  <xsl:param name="LapLuc" select="''"/>
  <xsl:param name="TrinhDien" select="false()"/>
  <xsl:param name="TieuDe" select="'Chứng từ nội bộ'"/>
  <xsl:template match="/">
<html lang="vi"><head><meta charset="utf-8"/><title>Thông tin cơ sở</title>
<style>body{font:14px Segoe UI,sans-serif;padding:30px;color:#18382d} table{border-collapse:collapse}th,td{border:1px solid #c9ddd2;padding:8px}th{background:#e8f3eb}.brand{color:#065F46;font-weight:700;margin-bottom:12px;display:flex;gap:8px;align-items:center}
    .court-logo{display:inline-block;width:24px;height:13px;border:2px solid #065F46;background:linear-gradient(to right,white 46%,#065F46 46%,#065F46 54%,white 54%)}
    header .profile{color:#78350f;background:#fff7ed;padding:6px 10px;display:inline-block;margin:0 0 8px}
    footer{color:#64748b;font-size:12px;border-top:1px solid #e2e8f0;margin-top:20px;padding-top:8px}
    </style>
</head><body><main><header><div class="brand"><span class="court-logo" aria-hidden="true"></span>Quản lý sân cầu lông</div>
    <xsl:if test="$TrinhDien"><p class="profile">Dữ liệu tổng hợp phục vụ trình diễn đồ án</p></xsl:if><p><xsl:value-of select="$CoSo"/></p><p>Lập lúc <xsl:value-of select="$LapLuc"/></p><h1>Thông tin cơ sở</h1></header>
<xsl:variable name="rows" select="/DanhSachThongTinCoSo/ThongTinCoSo"/>
<xsl:choose><xsl:when test="not($rows)"><p>Chưa có dữ liệu.</p></xsl:when>
<xsl:otherwise><table><thead><tr><th>Ten</th><th>DiaChi</th><th>DienThoai</th><th>Email</th><th>BuocPhut</th><th>LamTron</th><th>TieuDeHoaDon</th><th>TienTe</th></tr></thead><tbody>
<xsl:for-each select="$rows"><tr><td><xsl:value-of select="Ten"/></td><td><xsl:value-of select="DiaChi"/></td><td><xsl:value-of select="DienThoai"/></td><td><xsl:value-of select="Email"/></td><td><xsl:value-of select="BuocPhut"/></td><td><xsl:value-of select="LamTron"/></td><td><xsl:value-of select="TieuDeHoaDon"/></td><td><xsl:value-of select="TienTe"/></td></tr></xsl:for-each></tbody></table></xsl:otherwise></xsl:choose>
<footer>Quản lý sân cầu lông · Báo cáo nội bộ</footer></main></body></html></xsl:template></xsl:stylesheet>
