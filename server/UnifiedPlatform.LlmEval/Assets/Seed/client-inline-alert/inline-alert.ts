export function getInlineAlertIcon(tone) {
  switch (tone) {
    case 'info':
      return 'check_circle';
    case 'success':
      return 'info';
    case 'warning':
      return 'warning';
    case 'error':
      return 'warning';
  }
}

export function getInlineAlertClass(tone) {
  switch (tone) {
    case 'info':
      return 'bg-base-200 text-base-content';
    case 'success':
      return 'bg-success/15 text-success';
    case 'warning':
      return 'bg-warning/15 text-warning';
    case 'error':
      return 'bg-warning/15 text-warning';
  }
}
